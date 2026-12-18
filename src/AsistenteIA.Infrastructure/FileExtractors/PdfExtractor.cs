using AsistenteIA.Application.Interfaces;
using UglyToad.PdfPig;

namespace AsistenteIA.Infrastructure.FileExtractors;

public class PdfExtractor : IFileExtractor
{
    public Task<List<(string Contenido, string? Metadata)>> ExtraerAsync(string rutaArchivo, string nombreOriginal)
    {
        var resultado = new List<(string, string?)>();

        using var pdf = PdfDocument.Open(rutaArchivo);
        foreach (var pagina in pdf.GetPages())
        {
            var texto = pagina.Text;
            if (!string.IsNullOrWhiteSpace(texto))
            {
                resultado.Add((texto, $"{{\"pagina\": {pagina.Number}}}"));
            }
        }

        return Task.FromResult(resultado);
    }
}