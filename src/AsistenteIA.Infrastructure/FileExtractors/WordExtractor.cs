using AsistenteIA.Application.Interfaces;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.Text;

namespace AsistenteIA.Infrastructure.FileExtractors;

public class WordExtractor : IFileExtractor
{
    public Task<List<(string Contenido, string? Metadata)>> ExtraerAsync(string rutaArchivo, string nombreOriginal)
    {
        var resultado = new List<(string, string?)>();

        using var doc = WordprocessingDocument.Open(rutaArchivo, false);
        var body = doc.MainDocumentPart?.Document.Body;
        if (body == null) return Task.FromResult(resultado);

        // Agrupamos párrafos en bloques de ~10 para no generar un chunk por línea suelta
        var parrafos = body.Elements<Paragraph>()
            .Select(p => p.InnerText)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .ToList();

        const int parrafosPorBloque = 10;
        for (int i = 0; i < parrafos.Count; i += parrafosPorBloque)
        {
            var bloque = string.Join("\n", parrafos.Skip(i).Take(parrafosPorBloque));
            resultado.Add((bloque, $"{{\"bloque\": {i / parrafosPorBloque + 1}}}"));
        }

        return Task.FromResult(resultado);
    }
}