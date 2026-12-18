using AsistenteIA.Application.DTOs;
using AsistenteIA.Application.Interfaces;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace AsistenteIA.Infrastructure.Services;

public class AnalisisDocumentoService : IAnalisisDocumentoService
{
    private readonly IOllamaClient _ollama;
    private readonly ILogger<AnalisisDocumentoService> _logger;

    public AnalisisDocumentoService(IOllamaClient ollama, ILogger<AnalisisDocumentoService> logger)
    {
        _ollama = ollama;
        _logger = logger;
    }

    public async Task<AnalisisCalidadDocumento> AnalizarAsync(string nombreArchivo, string muestraTexto)
    {
        var mensajes = new List<MensajeChat>
        {
            new("system", """
                Analizás documentos subidos a un sistema de gestión documental empresarial, para ayudar
                al administrador a detectar documentos poco claros antes de publicarlos.

                Respondé ÚNICAMENTE con un JSON válido, sin markdown, con esta estructura exacta:
                {
                  "resumen": "resumen breve de 2-3 líneas sobre qué contiene el documento",
                  "nombreSugerido": "un nombre de archivo más descriptivo, o null si el nombre actual ya es claro",
                  "calidad": "Buena, Regular o Mala",
                  "advertencias": ["lista de problemas detectados, vacía si no hay ninguno"]
                }

                Criterios:
                - "Mala": el texto parece vacío, ilegible, cortado a la mitad, o no contiene información útil real.
                - "Regular": el contenido es parcialmente útil pero le falta claridad, contexto, o está desordenado.
                - "Buena": el contenido es claro y aprovechable.
                - Si el nombre del archivo es un código/id sin significado (ej: "1273678asda.pdf", "scan0012.pdf"),
                  sugerí un nombre descriptivo basado en el contenido real.
                """),
            new("user", $"Nombre del archivo: \"{nombreArchivo}\"\n\nContenido (muestra):\n{muestraTexto}")
        };

        var respuesta = "";
        // Modelo por defecto (3B) + JSON forzado
        await foreach (var fragmento in _ollama.GenerarRespuestaStreamAsync(mensajes, formatoJson: true))
        {
            respuesta += fragmento;
        }

        return ParsearRespuesta(respuesta);
    }

    private AnalisisCalidadDocumento ParsearRespuesta(string respuesta)
    {
        try
        {
            // Nos quedamos solo con lo que está entre la primera "{" y la última "}"
            var inicio = respuesta.IndexOf('{');
            var fin = respuesta.LastIndexOf('}');
            if (inicio < 0 || fin <= inicio)
                throw new JsonException("No se encontró un objeto JSON en la respuesta.");

            var json = JsonSerializer.Deserialize<JsonElement>(respuesta[inicio..(fin + 1)]);
            //var limpio = respuesta.Trim().Replace("```json", "").Replace("```", "").Trim();
            //var json = JsonSerializer.Deserialize<JsonElement>(limpio);

            var resumen = json.TryGetProperty("resumen", out var r) ? r.GetString() : null;
            var nombreSugerido = json.TryGetProperty("nombreSugerido", out var n) && n.ValueKind != JsonValueKind.Null ? n.GetString() : null;
            var calidad = json.TryGetProperty("calidad", out var c) ? c.GetString() ?? "Regular" : "Regular";
            var advertencias = json.TryGetProperty("advertencias", out var a) && a.ValueKind == JsonValueKind.Array
                ? a.EnumerateArray().Select(x => x.GetString() ?? "").Where(x => x != "").ToList()
                : new List<string>();

            return new AnalisisCalidadDocumento(resumen, nombreSugerido, calidad, advertencias);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "No se pudo parsear el análisis del documento. Respuesta cruda del modelo: {Respuesta}", respuesta);

            return new AnalisisCalidadDocumento(
                null, null, "Regular",
                new List<string> { "No se pudo generar un análisis automático de este documento. Revisalo manualmente." }
            );
        }
    }
}