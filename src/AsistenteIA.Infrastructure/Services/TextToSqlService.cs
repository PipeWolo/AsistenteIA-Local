using AsistenteIA.Application.DTOs;
using AsistenteIA.Application.Interfaces;
using AsistenteIA.Application.Services;
using AsistenteIA.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace AsistenteIA.Infrastructure.Services;

public class TextToSqlService : ITextToSqlService
{
    private readonly AppDbContext _db;
    private readonly IEncriptacionService _encriptacion;
    private readonly IOllamaClient _ollama;

    private readonly IConfiguration _config;

    public TextToSqlService(AppDbContext db, IEncriptacionService encriptacion, IOllamaClient ollama, IConfiguration config)
    {
        _db = db;
        _encriptacion = encriptacion;
        _ollama = ollama;
        _config = config;
    }

    private static bool EsNoDisponible(string respuesta)
    {
        // Acepta "NO_DISPONIBLE", "NO DISPONIBLE", "No disponible." o con un motivo detrás
        var soloLetras = new string(respuesta.Where(char.IsLetter).ToArray()).ToUpperInvariant();
        return soloLetras.StartsWith("NODISPONIBLE");
    }

    public async Task<ResultadoConsultaSql> ConsultarAsync(int fuenteDeDatosId, string pregunta, List<MensajeChat>? historial = null)
    {
        var fuente = await _db.FuentesDeDatos.FindAsync(fuenteDeDatosId);
        if (fuente == null || string.IsNullOrEmpty(fuente.EsquemaCacheado))
            return new ResultadoConsultaSql(false, null, null, "Fuente de datos no encontrada o sin esquema sincronizado.", MotivoFalloSql.ConfiguracionInvalida);

        var tablas = JsonSerializer.Deserialize<List<TablaEsquema>>(fuente.EsquemaCacheado)!;
        var nombresTablas = tablas.Select(t => t.Nombre).ToList();
        var esquemaTexto = string.Join("\n", tablas.Select(t =>
            $"Tabla {t.Nombre} ({string.Join(", ", t.Columnas.Select(c => $"{c.Nombre} {c.Tipo}"))})"));

        var connectionString = _encriptacion.Desencriptar(fuente.ConnectionStringEncriptado);

        const int maxIntentos = 3;
        string? sqlGenerado = null;
        string? ultimoError = null;

        for (int intento = 1; intento <= maxIntentos; intento++)
        {
            // En el primer intento, pedimos SQL normal. En los siguientes, le mandamos el error anterior para que se corrija.
            sqlGenerado = await GenerarSqlAsync(esquemaTexto, pregunta, historial, sqlGenerado, ultimoError);

            if (EsNoDisponible(sqlGenerado))
                return new ResultadoConsultaSql(false, null, null,
                    "La pregunta no se puede responder con los datos disponibles en esta fuente.",
                    MotivoFalloSql.NoDisponible);

            var (esValido, motivoRechazo) = SqlSeguridadValidator.Validar(sqlGenerado, nombresTablas);
            if (!esValido)
            {
                // Un rechazo de seguridad NO se reintenta — es una señal de que el modelo intentó algo indebido,
                // preferible cortar ahí antes que insistir.
                return new ResultadoConsultaSql(false, sqlGenerado, null, $"Consulta rechazada por seguridad: {motivoRechazo}", MotivoFalloSql.RechazoSeguridad);
            }

            try
            {
                var filas = await EjecutarConsultaAsync(connectionString, sqlGenerado);

                // Si la consulta devolvió filas pero todos los valores son null/vacíos,
                // es sospechoso de un filtro de texto demasiado estricto (comparación exacta fallida)
                var pareceVacio = filas.Count == 0 || filas.All(f => f.Values.All(v => v == null));

                if (pareceVacio && intento < maxIntentos)
                {
                    ultimoError = "La consulta se ejecutó correctamente pero no devolvió resultados. " +
                                  "Es posible que el filtro de texto (WHERE ... = 'valor') no coincida exactamente " +
                                  "con los datos reales. Revisá si deberías usar LIKE '%valor%' en vez de comparación exacta.";
                    continue; // pasa a la siguiente vuelta del for, generando un nuevo intento con este feedback
                }

                var primeraColumna = filas.FirstOrDefault()?.Keys.FirstOrDefault();
                if (primeraColumna != null && Regex.IsMatch(primeraColumna, "[a-z]Id$") && intento < maxIntentos)
                {
                    ultimoError = $"La consulta devolvió {primeraColumna}, que es un identificador numérico. " +
                                  "Haz JOIN con la tabla correspondiente y devuelve su columna Nombre.";
                    continue;
                }

                return new ResultadoConsultaSql(true, sqlGenerado, filas, null);
            }
            catch (Exception ex)
            {
                ultimoError = ex.Message;
                if (intento == maxIntentos)
                    return new ResultadoConsultaSql(false, sqlGenerado, null, $"Error al ejecutar la consulta tras {maxIntentos} intentos: {ultimoError}", MotivoFalloSql.ErrorEjecucion);
            }
        }

        return new ResultadoConsultaSql(false, sqlGenerado, null, "No se pudo generar una consulta válida.", MotivoFalloSql.ErrorEjecucion);
    }

    private async Task<string> GenerarSqlAsync(
    string esquemaTexto, string pregunta, List<MensajeChat>? historial,
    string? sqlPrevioFallido, string? errorPrevio)
    {
        var fechaHoy = DateTime.Now.ToString("yyyy-MM-dd");

        var mensajes = new List<MensajeChat>
        {
            new("system", $"""
            Eres un generador de consultas SQL Server (T-SQL). No generes MySQL ni PostgreSQL.
            Fecha de HOY: {fechaHoy}

            Tablas disponibles (usa SOLO estas):
            {esquemaTexto}

            Reglas:
            1. Solo SELECT. Nunca INSERT, UPDATE, DELETE, DROP ni nada que modifique datos.
            2. Usa solo las tablas y columnas listadas. Si la pregunta no se puede responder con ellas
               (por ejemplo, pide "clientes" y no existe esa tabla), responde exactamente: NO_DISPONIBLE
            3. Para limitar filas usa SELECT TOP 100 al inicio. Nunca LIMIT.
            4. Con JOIN, verifica que cada columna pertenezca a la tabla de su alias.
            5. Calcula siempre en el SQL (SUM, COUNT, AVG) con un alias claro. NUNCA muestres un identificador
               numérico (columnas terminadas en Id, como VendedorId) como respuesta: haz JOIN con la tabla
               correspondiente y devuelve su columna Nombre.
            6. Filtros de texto: LIKE '%valor%', nunca =.
            7. Fechas sin año: usa el año de HOY, con MONTH() y YEAR().
            8. "Quién vendió más" y rankings sin aclarar: ordena por MONTO TOTAL (dinero), de mayor a menor.
            9. Seguimientos ("¿y el segundo?"): modifica la consulta SQL anterior del historial.
               Para "el segundo" usa ORDER BY ... OFFSET 1 ROWS FETCH NEXT 1 ROWS ONLY (sin TOP).
            10. Responde SOLO con el SQL, sin explicaciones, sin markdown, sin punto y coma final.

            Ejemplos:
            P: ¿Cuánto se vendió en la sucursal de Concepción?
            R: SELECT SUM(V.MontoTotal) AS TotalVendido FROM Ventas V INNER JOIN Vendedores Vd ON Vd.Id = V.VendedorId INNER JOIN Sucursales S ON Vd.SucursalId = S.Id WHERE S.Nombre LIKE '%Concepción%'
            P: ¿Cuántas ventas hubo en agosto?
            R: SELECT COUNT(*) AS TotalVentas FROM Ventas WHERE MONTH(Fecha) = 8 AND YEAR(Fecha) = YEAR(GETDATE())
            P: ¿Quién vendió menos?
            R: SELECT TOP 1 Vd.Nombre, SUM(V.MontoTotal) AS TotalVendido FROM Ventas V INNER JOIN Vendedores Vd ON Vd.Id = V.VendedorId GROUP BY Vd.Nombre ORDER BY TotalVendido ASC
            """)
        };

        if (historial != null)
        {
            mensajes.AddRange(historial);
        }

        mensajes.Add(new MensajeChat("user", pregunta));

        // Si venimos de un intento fallido, le mostramos al modelo su propio error para que se corrija
        if (sqlPrevioFallido != null && errorPrevio != null)
        {
            mensajes.Add(new MensajeChat("assistant", sqlPrevioFallido));
            mensajes.Add(new MensajeChat("user", $"""
            Esa consulta SQL generó este error: {errorPrevio}
            Corregí la consulta. Respondé ÚNICAMENTE con el SQL corregido, sin explicaciones.
            """));
        }

        var respuesta = "";
        var modeloSql = _config["Ollama:ModeloSql"]; // null = usa el modelo general
        await foreach (var fragmento in _ollama.GenerarRespuestaStreamAsync(mensajes, modeloSql))
        {
            respuesta += fragmento;
        }

        return LimpiarRespuestaSql(respuesta);
    }

    private static string LimpiarRespuestaSql(string respuesta)
    {
        var limpio = respuesta.Trim();
        limpio = limpio.Replace("```sql", "").Replace("```", "");
        limpio = limpio.Trim().TrimEnd(';');

        // Red de seguridad: si el modelo usó sintaxis LIMIT (MySQL/Postgres) en vez de TOP (SQL Server),
        // lo convertimos automáticamente en vez de fallar directamente.
        var matchLimit = System.Text.RegularExpressions.Regex.Match(limpio, @"LIMIT\s+(\d+)\s*$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (matchLimit.Success)
        {
            var cantidad = matchLimit.Groups[1].Value;
            limpio = limpio.Substring(0, matchLimit.Index).Trim();

            // Insertamos "TOP N" justo después del primer SELECT
            limpio = System.Text.RegularExpressions.Regex.Replace(
                limpio, @"^SELECT\s+", $"SELECT TOP {cantidad} ",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }

        return limpio;
    }

    private static async Task<List<Dictionary<string, object?>>> EjecutarConsultaAsync(string connectionString, string sql)
    {
        var resultado = new List<Dictionary<string, object?>>();

        using var conexion = new SqlConnection(connectionString);
        await conexion.OpenAsync();

        using var comando = new SqlCommand(sql, conexion);
        comando.CommandTimeout = 10; // segundos; evita que una consulta mal generada cuelgue el sistema

        using var reader = await comando.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var fila = new Dictionary<string, object?>();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                fila[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
            }
            resultado.Add(fila);
        }

        return resultado;
    }
}