using AsistenteIA.Application.Interfaces;
using System.Globalization;
using System.Text;

namespace AsistenteIA.Infrastructure.Services;

public class RouterService : IRouterService
{
    private readonly IOllamaClient _ollama;

    public RouterService(IOllamaClient ollama)
    {
        _ollama = ollama;
    }

    private static readonly string[] FrasesDeDatos =
    {
        "cuantos", "cuantas", "cuanto ", "vendio", "vendieron", "mas vendido",
        "mas caro", "mas barato", "menos stock", "promedio", "total de", "ranking"
    };

    private static string SinTildes(string texto)
    {
        var sb = new StringBuilder();
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        return sb.ToString().ToLowerInvariant();
    }

    private static readonly string[] PalabrasClaveForzarSql =
    {
        "base de datos", "la bd", "en la bd", "tabla ", "consulta sql", "en el sistema de datos"
    };
    private static readonly string[] InicioSeguimiento =
    {
        "y ", "y,", "también ", "tambien ", "el segundo", "el tercero",
        "el siguiente", "los demás", "los demas", "el anterior"
    };

    private static bool EsSeguimientoCorto(string preguntaNormalizada)
    {
        var texto = preguntaNormalizada.TrimStart('¿', ' ');
        var palabras = texto.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;
        return palabras <= 7 && InicioSeguimiento.Any(inicio => texto.StartsWith(inicio));
    }

    public async Task<TipoConsulta> ClasificarAsync(string pregunta, bool hayFuentesDeDatosDisponibles, TipoConsulta? tipoRespuestaAnterior = null)
    {
        if (!hayFuentesDeDatosDisponibles)
            return TipoConsulta.Documentos;

        var preguntaNormalizada = pregunta.ToLowerInvariant().Trim();

        // 1. Instrucción explícita del usuario ("busca en la base de datos")
        if (PalabrasClaveForzarSql.Any(palabra => preguntaNormalizada.Contains(palabra)))
            return TipoConsulta.DatosEstructurados;

        // 2. Seguimiento corto: hereda el camino de la respuesta anterior
        if (tipoRespuestaAnterior.HasValue && EsSeguimientoCorto(preguntaNormalizada))
            return tipoRespuestaAnterior.Value;

        // 2b. Palabras típicas de conteo/ranking (salvo preguntas de procedimiento: "¿cómo...?")
        var sinTildes = SinTildes(pregunta).TrimStart('¿', ' ');
        if (!sinTildes.StartsWith("como ") && FrasesDeDatos.Any(f => sinTildes.Contains(f)))
            return TipoConsulta.DatosEstructurados;

        if (PalabrasClaveForzarSql.Any(palabra => preguntaNormalizada.Contains(palabra)))
            return TipoConsulta.DatosEstructurados;

        var mensajes = new List<MensajeChat>
    {
        new("system", """
            Tu única tarea es clasificar una pregunta en UNA de estas dos categorías:

            DATOS: la pregunta busca información que vive en registros estructurados de negocio...
            DOCUMENTOS: la pregunta busca información descriptiva...

            Respondé ÚNICAMENTE con una palabra: DATOS o DOCUMENTOS. Sin explicaciones.
            """),
        new("user", pregunta)
    };

        var respuesta = "";
        // Usamos el modelo chico y rápido acá, no el modelo general
        await foreach (var fragmento in _ollama.GenerarRespuestaStreamAsync(mensajes, _ollama.ObtenerModeloRouter()))
        {
            respuesta += fragmento;
        }

        return respuesta.Trim().StartsWith("DATOS", StringComparison.OrdinalIgnoreCase)
            ? TipoConsulta.DatosEstructurados
            : TipoConsulta.Documentos;
    }
}