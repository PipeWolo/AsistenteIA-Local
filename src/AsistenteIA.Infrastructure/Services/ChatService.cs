using AsistenteIA.Application.DTOs;
using AsistenteIA.Application.Interfaces;
using AsistenteIA.Domain.Entities;
using AsistenteIA.Domain.Enums;
using AsistenteIA.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AsistenteIA.Infrastructure.Services;

public class ChatService : IChatService
{
    private readonly AppDbContext _db;
    private readonly IVectorSearchService _vectorSearch;
    private readonly IOllamaClient _ollama;
    private readonly IRouterService _router;
    private readonly IFuenteDeDatosService _fuentesDeDatos;
    private readonly ITextToSqlService _textToSql;
    private readonly ILogger<ChatService> _logger;

    public ChatService(
        AppDbContext db, IVectorSearchService vectorSearch, IOllamaClient ollama,
        IRouterService router, IFuenteDeDatosService fuentesDeDatos, ITextToSqlService textToSql,
        ILogger<ChatService> logger)
    {
        _db = db;
        _vectorSearch = vectorSearch;
        _ollama = ollama;
        _router = router;
        _fuentesDeDatos = fuentesDeDatos;
        _textToSql = textToSql;
        _logger = logger;
    }

    private static string? FormatearValor(object? valor) => valor switch
    {
        null => null,
        decimal d => d % 1 == 0
            ? d.ToString("N0", CultureInfo.GetCultureInfo("es-CL"))
            : d.ToString("N2", CultureInfo.GetCultureInfo("es-CL")),
        double d => d.ToString("N2", CultureInfo.GetCultureInfo("es-CL")),
        DateTime dt => dt.ToString("dd-MM-yyyy"),
        _ => valor.ToString()
    };

    // "TotalVendido" -> "Total vendido"
    private static string HumanizarColumna(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return "Resultado";
        var conEspacios = Regex.Replace(nombre.Replace('_', ' '), "(?<=[a-záéíóúñ])(?=[A-Z])", " ");
        return char.ToUpper(conEspacios[0]) + conEspacios[1..].ToLowerInvariant();
    }

    private static string FormatearResultadoDirecto(List<Dictionary<string, object?>> filas)
    {
        if (filas.Count == 0 || filas.All(f => f.Values.All(v => v == null)))
            return "No se encontraron registros para esa consulta.";

        // Un solo valor (COUNT, SUM, AVG): "Total ventas: 12"
        if (filas.Count == 1 && filas[0].Count == 1)
        {
            var (columna, valor) = filas[0].First();
            return $"{HumanizarColumna(columna)}: {FormatearValor(valor)}";
        }

        const int maxFilasMostradas = 20;

        var lineas = filas.Take(maxFilasMostradas).Select(fila =>
        {
            var campos = fila.ToList();
            string Campo(KeyValuePair<string, object?> c) =>
                $"{HumanizarColumna(c.Key)}: {FormatearValor(c.Value) ?? "sin dato"}";

            // Si la primera columna es texto (un nombre), la usamos como etiqueta de la fila
            if (campos[0].Value is string etiqueta && campos.Count > 1)
                return $"• {etiqueta} — {string.Join(" · ", campos.Skip(1).Select(Campo))}";

            return "• " + string.Join(" · ", campos.Select(Campo));
        });

        var encabezado = filas.Count == 1 ? "" : $"Encontré {filas.Count} resultados:\n";
        var pie = filas.Count > maxFilasMostradas ? $"\n…y {filas.Count - maxFilasMostradas} más." : "";

        return encabezado + string.Join("\n", lineas) + pie;
    }

    private static readonly string[] FrasesMeta =
    {
        "de donde sacaste", "de dónde sacaste", "de donde salio", "de dónde salió",
        "de donde sale", "de dónde sale", "cual es la fuente", "cuál es la fuente",
        "que fuente", "qué fuente", "como lo sabes", "cómo lo sabes",
        "en que te basas", "en qué te basas"
    };

    private static bool EsPreguntaMeta(string mensaje)
    {
        var texto = mensaje.ToLowerInvariant();
        var palabras = texto.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        return palabras <= 12 && FrasesMeta.Any(frase => texto.Contains(frase));
    }

    private static MetadataFuenteMensaje? ParsearMetadata(string? json)
    {
        if (string.IsNullOrEmpty(json)) return null;

        try
        {
            var meta = JsonSerializer.Deserialize<MetadataFuenteMensaje>(json);
            if (meta != null && !string.IsNullOrEmpty(meta.Tipo)) return meta;
        }
        catch (JsonException) { /* probamos el formato viejo */ }

        try
        {
            var formatoViejo = JsonSerializer.Deserialize<List<FuenteResponse>>(json);
            return new MetadataFuenteMensaje("documentos", formatoViejo ?? new List<FuenteResponse>(), null);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    // Devuelve los turnos (pregunta + respuesta) del historial, separando los de SQL de los demás
    private static List<Mensaje> FiltrarHistorial(List<Mensaje> historial, bool soloSql)
    {
        var ordenado = historial.OrderBy(m => m.FechaEnvio).ToList();
        var resultado = new List<Mensaje>();

        for (int i = 0; i + 1 < ordenado.Count; i++)
        {
            var pregunta = ordenado[i];
            var respuesta = ordenado[i + 1];
            if (pregunta.Rol != RolMensaje.Usuario || respuesta.Rol != RolMensaje.Asistente) continue;

            var esSql = ParsearMetadata(respuesta.ChunksUtilizados)?.Tipo == "sql";
            if (esSql == soloSql)
            {
                resultado.Add(pregunta);
                resultado.Add(respuesta);
            }
            i++; // saltamos la respuesta, ya procesada
        }
        return resultado;
    }

    private static List<MensajeChat> ConstruirHistorialParaSql(List<Mensaje> historial)
    {
        return FiltrarHistorial(historial, soloSql: true)
            .Select(m => m.Rol == RolMensaje.Usuario
                ? new MensajeChat("user", m.Contenido)
                // Para SQL el historial útil es la consulta anterior, no la respuesta formateada
                : new MensajeChat("assistant", ParsearMetadata(m.ChunksUtilizados)?.FuenteSql?.SqlEjecutado ?? m.Contenido))
            .ToList();
    }

    // Última respuesta "real" del asistente (ignora las respuestas meta)
    private static MetadataFuenteMensaje? ObtenerMetadataUltimaRespuesta(List<Mensaje> historial)
    {
        return historial
            .Where(m => m.Rol == RolMensaje.Asistente)
            .OrderByDescending(m => m.FechaEnvio)
            .Select(m => ParsearMetadata(m.ChunksUtilizados))
            .FirstOrDefault(meta => meta != null && meta.Tipo != "meta");
    }

    private static string ConstruirRespuestaMeta(MetadataFuenteMensaje? meta, bool esAdmin)
    {
        if (meta == null || (meta.FuenteSql == null && (meta.Fuentes == null || meta.Fuentes.Count == 0)))
            return "Mi respuesta anterior no se apoyó en ningún documento ni consulta de datos. " +
                   "Si te pareció poco confiable, reformula la pregunta y la busco de nuevo.";

        if (meta.FuenteSql != null)
        {
            var texto = $"Esa información la obtuve consultando la fuente de datos «{meta.FuenteSql.FuenteDeDatosNombre}».";
            // El SQL expone nombres internos de tablas, así que solo lo ve el Admin
            if (esAdmin)
                texto += $"\n\nConsulta ejecutada:\n{meta.FuenteSql.SqlEjecutado}";
            return texto;
        }

        var nombres = string.Join(", ", meta.Fuentes!.Select(f => f.DocumentoNombre));
        return $"Esa información la saqué de estos documentos: {nombres}.";
    }

    private static string MensajeAmigableFalloSql(MotivoFalloSql? motivo) => motivo switch
    {
        MotivoFalloSql.NoDisponible =>
            "No encontré esa información en los datos disponibles. Si crees que debería estar, intenta reformular la pregunta.",
        MotivoFalloSql.RechazoSeguridad =>
            "No pude armar una consulta segura para esa pregunta. Intenta reformularla con otras palabras.",
        _ =>
            "No pude obtener esa información en este momento. Intenta reformular la pregunta y, si el problema continúa, avisa al administrador."
    };

    public async Task<MensajeResponse> EnviarMensajeAsync(int usuarioId, List<int> departamentosUsuario, bool esAdmin, EnviarMensajeRequest request)
    {
        var respuestaCompleta = new StringBuilder();
        int conversacionId = 0;
        List<FuenteResponse> fuentes = new();
        int tiempoMs = 0;

        await foreach (var evento in EnviarMensajeStreamAsync(usuarioId, departamentosUsuario, esAdmin, request))
        {
            switch (evento)
            {
                case StreamInicio ini:
                    conversacionId = ini.ConversacionId;
                    fuentes = ini.Fuentes;
                    break;
                case StreamFragmento frag:
                    respuestaCompleta.Append(frag.Texto);
                    break;
                case StreamFin fin:
                    tiempoMs = fin.TiempoRespuestaMs;
                    break;
            }
        }

        return new MensajeResponse(conversacionId, respuestaCompleta.ToString(), fuentes, tiempoMs);
    }

    //private static string ArmarPrompt(string pregunta, List<ChunkConSimilitud> chunks, List<Mensaje> historial)
    //{
    //    var seccionHistorial = "";
    //    if (historial.Count > 0)
    //    {
    //        var lineasHistorial = historial.Select(m =>
    //            $"{(m.Rol == RolMensaje.Usuario ? "Usuario" : "Asistente")}: {m.Contenido}");
    //        seccionHistorial = $"""

    //        HISTORIAL RECIENTE DE LA CONVERSACIÓN (para mantener contexto, no repitas esta info salvo que sea relevante):
    //        {string.Join("\n", lineasHistorial)}

    //        """;
    //    }

    //    if (chunks.Count == 0)
    //    {
    //        return $"""
    //        Sos un asistente interno de una empresa.
    //        {seccionHistorial}
    //        El usuario preguntó: "{pregunta}"
    //        No se encontró información relevante en los documentos disponibles para esta pregunta puntual.
    //        Respondé indicando amablemente que no tenés información sobre eso en los documentos cargados, sin inventar una respuesta.
    //        Si la pregunta hace referencia a algo mencionado antes en el historial, podés usar esa información previa aunque no esté en documentos nuevos.
    //        """;
    //    }

    //    var contexto = string.Join("\n\n---\n\n", chunks.Select((c, i) =>
    //        $"[Fuente {i + 1} - {c.DocumentoNombre}]\n{c.Contenido}"));

    //    return $"""
    //    Sos un asistente interno de una empresa. Respondé la pregunta del usuario basándote en el siguiente contexto extraído de documentos internos y, si aplica, en el historial reciente de la conversación.

    //    Reglas importantes:
    //    - Si el contexto no contiene información suficiente para responder, decilo claramente en vez de inventar datos.
    //    - No menciones que estás usando "fuentes" ni "contexto" en tu respuesta, respondé de forma natural.
    //    - Si detectás información sensible en el contexto (contraseñas, credenciales), igual respondé normalmente ya que el usuario tiene autorización para verla, pero no la repitas innecesariamente si no fue pedida explícitamente.
    //    - Sé conciso y directo. Si la respuesta requiere pasos, enumeralos.
    //    {seccionHistorial}
    //    CONTEXTO DE DOCUMENTOS:
    //    {contexto}

    //    PREGUNTA ACTUAL DEL USUARIO:
    //    {pregunta}

    //    RESPUESTA:
    //    """;
    //}

    private static List<MensajeChat> ArmarMensajes(string pregunta, List<ChunkConSimilitud> chunks, List<Mensaje> historial)
    {
        var mensajes = new List<MensajeChat>();

        var systemPrompt = """
        Sos un asistente interno de una empresa, orientado a ayudar a empleados a encontrar información en documentos corporativos (manuales, procedimientos, planillas de datos).

        Reglas que debés seguir siempre:
        1. Respondé ÚNICAMENTE basándote en el CONTEXTO de documentos que se te proporciona en cada pregunta. Nunca inventes información que no esté ahí.
        2. Si el contexto no tiene información suficiente para responder con certeza, decilo explícitamente en vez de adivinar o completar con conocimiento general.
        3. Podés usar el historial de la conversación para entender preguntas de seguimiento, pero la respuesta factual siempre debe basarse en el contexto de documentos.
        4. Respondé de forma clara y directa. Si la respuesta involucra pasos o una secuencia, numeralos.
        5. No menciones frases como "según el contexto" o "en el documento dice" — respondé de forma natural, como si simplemente supieras la información.
        6. Si la pregunta no tiene relación alguna con el contenido disponible ni con el historial, indicá amablemente que no tenés esa información disponible.
        7. CRÍTICO: NUNCA digas que "buscaste en la base de datos", "consultaste el sistema" o cualquier frase que sugiera
           que accediste a datos estructurados o una BD. Vos SOLO trabajás con el texto de documentos que se te entrega
           como contexto. Si no tenés la información en el contexto, decí claramente que no la encontraste en los documentos
           disponibles, y sugerí que quizás esa información viva en otro sistema (sin inventar cuál).
        8. Nunca inventes cifras, montos, direcciones, ni ningún dato específico que no esté literalmente en el contexto
           proporcionado. Si no está, decilo.
        9. Responde únicamente la PREGUNTA ACTUAL. Los mensajes anteriores del historial ya fueron
           respondidos: úsalos solo para entender referencias como «¿y el segundo?».
        """;

        mensajes.Add(new MensajeChat("system", systemPrompt));

        // Historial real, con sus roles correctos (esto es lo que gana al usar /api/chat)
        foreach (var m in historial)
        {
            mensajes.Add(new MensajeChat(m.Rol == RolMensaje.Usuario ? "user" : "assistant", m.Contenido));
        }

        string mensajeUsuarioFinal;
        if (chunks.Count == 0)
        {
            mensajeUsuarioFinal = $"""
            Pregunta: {pregunta}

            (No se encontró contexto de documentos relevante para esta pregunta)
            """;
        }
        else
        {
            var contexto = string.Join("\n\n---\n\n", chunks.Select((c, i) =>
                $"[Fuente {i + 1} - {c.DocumentoNombre}]\n{c.Contenido}"));

            mensajeUsuarioFinal = $"""
            CONTEXTO DE DOCUMENTOS:
            {contexto}

            PREGUNTA: {pregunta}
            """;
        }

        mensajes.Add(new MensajeChat("user", mensajeUsuarioFinal));

        return mensajes;
    }

    private static string GenerarTituloCorto(string mensaje)
    {
        return mensaje.Length <= 50 ? mensaje : mensaje[..50] + "...";
    }

    public async Task<List<ConversacionResumen>> ListarConversacionesAsync(int usuarioId)
    {
        return await _db.Conversaciones
            .Where(c => c.UsuarioId == usuarioId)
            .OrderByDescending(c => c.FechaUltimaActividad)
            .Select(c => new ConversacionResumen(c.Id, c.Titulo, c.FechaUltimaActividad))
            .ToListAsync();
    }

    public async Task<ConversacionCompleta?> ObtenerConversacionAsync(int conversacionId, int usuarioId)
    {
        var conversacion = await _db.Conversaciones
            .Include(c => c.Mensajes)
            .FirstOrDefaultAsync(c => c.Id == conversacionId && c.UsuarioId == usuarioId);

        if (conversacion == null) return null;

        var mensajes = conversacion.Mensajes
            .OrderBy(m => m.FechaEnvio)
            .Select(m =>
            {
                var (fuentes, fuenteSql) = ParsearMetadataFuente(m.ChunksUtilizados);
                return new MensajeHistorial(m.Id, m.Rol.ToString(), m.Contenido, m.FechaEnvio, fuentes, fuenteSql, m.TiempoRespuestaMs);
            })
            .ToList();

        return new ConversacionCompleta(conversacion.Id, conversacion.Titulo, mensajes);
    }

    private static (List<FuenteResponse> Fuentes, FuenteSql? FuenteSql) ParsearMetadataFuente(string? json)
    {
        if (string.IsNullOrEmpty(json))
            return (new List<FuenteResponse>(), null);

        try
        {
            // Formato nuevo: objeto con "tipo", "fuentes"/"fuenteSql"
            var metadata = JsonSerializer.Deserialize<MetadataFuenteMensaje>(json);
            if (metadata != null && !string.IsNullOrEmpty(metadata.Tipo))
            {
                return (metadata.Fuentes ?? new List<FuenteResponse>(), metadata.FuenteSql);
            }
        }
        catch (JsonException)
        {
            // No era el formato nuevo; probamos el formato viejo a continuación
        }

        try
        {
            // Formato viejo: una lista plana de FuenteResponse (mensajes guardados antes de este cambio)
            var fuentesFormatoViejo = JsonSerializer.Deserialize<List<FuenteResponse>>(json);
            return (fuentesFormatoViejo ?? new List<FuenteResponse>(), null);
        }
        catch (JsonException)
        {
            // Si ninguno de los dos formatos calza, devolvemos vacío en vez de romper la carga de la conversación
            return (new List<FuenteResponse>(), null);
        }
    }

    public async IAsyncEnumerable<StreamEvento> EnviarMensajeStreamAsync(
    int usuarioId, List<int> departamentosUsuario, bool esAdmin, EnviarMensajeRequest request,
    [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var cronometro = Stopwatch.StartNew();
        List<int>? filtroDepartamentos = esAdmin ? null : departamentosUsuario;

        if (!esAdmin && departamentosUsuario.Count == 0)
        {
            yield return new StreamInicio(request.ConversacionId ?? 0, new List<FuenteResponse>());
            yield return new StreamFragmento("No tienes departamentos asignados todavía, así que no puedo buscar información para ti. Contacta a un administrador.");
            yield return new StreamFin(0);
            yield break;
        }

        var conversacion = request.ConversacionId.HasValue
            ? await _db.Conversaciones.Include(c => c.Mensajes).FirstOrDefaultAsync(c => c.Id == request.ConversacionId.Value, cancellationToken)
            : null;

        var esConversacionNueva = conversacion == null;
        if (conversacion == null)
        {
            conversacion = new Conversacion { UsuarioId = usuarioId, Titulo = GenerarTituloCorto(request.Mensaje) };
            _db.Conversaciones.Add(conversacion);
            await _db.SaveChangesAsync(cancellationToken);
        }

        var historialReciente = esConversacionNueva
            ? new List<Mensaje>()
            : conversacion.Mensajes.OrderByDescending(m => m.FechaEnvio).Take(6).OrderBy(m => m.FechaEnvio).ToList();

        string respuestaFinal = string.Empty;
        string tipoMetadata = "documentos"; // "sql" | "documentos" | "meta"
        List<FuenteResponse> fuentesDocumentos = new();
        FuenteSql? fuenteSql = null;

        if (!esConversacionNueva && EsPreguntaMeta(request.Mensaje))
        {
            // --- CAMINO META: respondemos con la trazabilidad real guardada, sin LLM ---
            var metaAnterior = ObtenerMetadataUltimaRespuesta(historialReciente);
            respuestaFinal = ConstruirRespuestaMeta(metaAnterior, esAdmin);
            tipoMetadata = "meta";

            yield return new StreamInicio(conversacion.Id, new List<FuenteResponse>());
            yield return new StreamFragmento(respuestaFinal);
        }
        else
        {
            var fuentesDeDatosDisponibles = esAdmin
                ? await ObtenerTodasLasFuentesActivasAsync()
                : await _fuentesDeDatos.ObtenerFuentesPorDepartamentosAsync(departamentosUsuario);

            // Camino de la respuesta anterior, para que el router entienda los seguimientos cortos
            var tipoAnterior = ObtenerMetadataUltimaRespuesta(historialReciente)?.Tipo switch
            {
                "sql" => (TipoConsulta?)TipoConsulta.DatosEstructurados,
                "documentos" => TipoConsulta.Documentos,
                _ => null
            };

            var tipoConsulta = await _router.ClasificarAsync(request.Mensaje, fuentesDeDatosDisponibles.Count > 0, tipoAnterior);
            var usarRag = tipoConsulta == TipoConsulta.Documentos;

            yield return new StreamEstado(usarRag ? "📄 Buscando en documentos..." : "📊 Consultando base de datos...");

            if (!usarRag)
            {
                var fuenteId = fuentesDeDatosDisponibles.First();

                var historialParaSql = ConstruirHistorialParaSql(historialReciente);

                var resultado = await _textToSql.ConsultarAsync(fuenteId, request.Mensaje, historialParaSql);

                if (!resultado.Exitoso && resultado.Motivo == MotivoFalloSql.NoDisponible)
                {
                    // Las tablas no pueden responder esto: probamos con los documentos
                    _logger.LogInformation("SQL respondió NO_DISPONIBLE; se prueba con documentos. Pregunta: {Pregunta}", request.Mensaje);
                    usarRag = true;
                    yield return new StreamEstado("📄 Buscando en documentos...");
                }
                else
                {
                    tipoMetadata = "sql";
                    yield return new StreamInicio(conversacion.Id, new List<FuenteResponse>());

                    if (!resultado.Exitoso)
                    {
                        _logger.LogWarning(
                            "Consulta SQL fallida. Motivo: {Motivo}. SQL: {Sql}. Detalle: {Detalle}",
                            resultado.Motivo, resultado.SqlGenerado, resultado.MensajeError);

                        respuestaFinal = MensajeAmigableFalloSql(resultado.Motivo);
                        yield return new StreamFragmento(respuestaFinal);
                    }
                    else
                    {
                        // NUEVO: registramos el SQL también cuando funciona
                        _logger.LogInformation("SQL ejecutado: {Sql}", resultado.SqlGenerado);

                        respuestaFinal = FormatearResultadoDirecto(resultado.Filas!);

                        var nombreFuente = (await _db.FuentesDeDatos.FindAsync(fuenteId))?.Nombre ?? "Fuente de datos";
                        fuenteSql = new FuenteSql(fuenteId, nombreFuente, resultado.SqlGenerado!);

                        yield return new StreamFragmento(respuestaFinal); 
                    }
                }
            }

            if (usarRag)
            {
                tipoMetadata = "documentos";
                var chunksRelevantes = await _vectorSearch.BuscarChunksRelevantesAsync(request.Mensaje, filtroDepartamentos, topN: 3);

                if (chunksRelevantes.Count == 0)
                {
                    respuestaFinal = "No encontré información sobre eso en los documentos disponibles para tu departamento.";
                    yield return new StreamInicio(conversacion.Id, new List<FuenteResponse>());
                    yield return new StreamFragmento(respuestaFinal);
                }
                else
                {
                    fuentesDocumentos = chunksRelevantes
                        .Select(c => new FuenteResponse(c.DocumentoId, c.DocumentoNombre, c.Similitud))
                        .DistinctBy(f => f.DocumentoId).ToList();

                    yield return new StreamInicio(conversacion.Id, fuentesDocumentos);

                    var mensajesChat = ArmarMensajes(request.Mensaje, chunksRelevantes, FiltrarHistorial(historialReciente, soloSql: false));
                    var respuestaCompleta = new StringBuilder();

                    await foreach (var fragmento in _ollama.GenerarRespuestaStreamAsync(mensajesChat, cancellationToken: cancellationToken))
                    {
                        respuestaCompleta.Append(fragmento);
                        yield return new StreamFragmento(fragmento);
                    }

                    respuestaFinal = respuestaCompleta.ToString();
                }
            }
        }

        cronometro.Stop();

        _db.Mensajes.Add(new Mensaje { ConversacionId = conversacion.Id, Rol = RolMensaje.Usuario, Contenido = request.Mensaje });

        var metadata = new MetadataFuenteMensaje(
            tipoMetadata,
            tipoMetadata == "documentos" ? fuentesDocumentos : null,
            tipoMetadata == "sql" ? fuenteSql : null);

        _db.Mensajes.Add(new Mensaje
        {
            ConversacionId = conversacion.Id,
            Rol = RolMensaje.Asistente,
            Contenido = respuestaFinal,
            ChunksUtilizados = JsonSerializer.Serialize(metadata),
            TiempoRespuestaMs = (int)cronometro.ElapsedMilliseconds
        });
        conversacion.FechaUltimaActividad = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        yield return new StreamFin((int)cronometro.ElapsedMilliseconds);
    }

    private async Task<string> ExplicarResultadoSqlAsync(string pregunta, List<Dictionary<string, object?>> filas)
    {
        if (filas.Count == 1 && filas[0].Count == 1)
        {
            var valor = FormatearValor(filas[0].Values.First());
            return $"El resultado es: {valor ?? "sin datos"}.";
        }

        var filasFormateadas = filas
            .Select(f => f.ToDictionary(kv => kv.Key, kv => FormatearValor(kv.Value)))
            .ToList();
        var datosJson = JsonSerializer.Serialize(filasFormateadas);
        var mensajes = new List<MensajeChat>
    {
        new("system", """
            Sos un asistente que presenta resultados de datos en lenguaje natural, claro y directo.
            Se te da una pregunta y el resultado de una consulta en formato JSON.

            REGLAS CRÍTICAS:
            1. NUNCA hagas cálculos matemáticos (sumas, promedios, porcentajes) sobre los datos recibidos.
               Si necesitás un total, ese valor YA debería venir calculado en el JSON; si no está ahí,
               NO lo inventes ni lo calcules vos: simplemente listá los valores tal cual los recibiste.
            2. Nunca inventes, redondees creativamente, ni completes con valores que no estén literalmente
               en los datos recibidos.
            3. Si el JSON está vacío o todos los valores son null, decí explícitamente que no se encontraron
               registros, sin inventar ninguna cifra.
            4. Simplemente describí o listá lo que ves en los datos, de forma conversacional, sin mencionar
               "JSON" ni "consulta SQL
            5. No agregues unidades ni monedas que no aparezcan en los datos. No digas "unidades",
            "pesos" ni "dólares" salvo que el nombre de la columna lo indique
            (por ejemplo, una columna llamada Cantidad sí son unidades).".
            """),
        new("user", $"Pregunta: {pregunta}\n\nDatos obtenidos: {datosJson}")
    };

        var respuesta = "";
        await foreach (var fragmento in _ollama.GenerarRespuestaStreamAsync(mensajes))
        {
            respuesta += fragmento;
        }
        return respuesta;
    }

    private async Task<List<int>> ObtenerTodasLasFuentesActivasAsync()
    {
        return await _db.FuentesDeDatos.Where(f => f.Activo).Select(f => f.Id).ToListAsync();
    }

    private static async IAsyncEnumerable<string> DividirEnFragmentos(string texto, [EnumeratorCancellation] CancellationToken ct)
    {
        // Como la explicación de SQL no viene de un streaming real (la esperamos completa),
        // simulamos el efecto de streaming dividiendo en palabras, para mantener consistencia visual en el front.
        foreach (var palabra in texto.Split(' '))
        {
            if (ct.IsCancellationRequested) yield break;
            yield return palabra + " ";
            await Task.Delay(15, ct); // pequeño delay para que se note el efecto, ajustable
        }
    }
}