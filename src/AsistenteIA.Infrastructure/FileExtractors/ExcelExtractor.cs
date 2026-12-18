using AsistenteIA.Application.Interfaces;
using ClosedXML.Excel;
using System.Text;

namespace AsistenteIA.Infrastructure.FileExtractors;

public class ExcelExtractor : IFileExtractor
{
    public Task<List<(string Contenido, string? Metadata)>> ExtraerAsync(string rutaArchivo, string nombreOriginal)
    {
        var resultado = new List<(string, string?)>();
        var nombreDocumento = Path.GetFileNameWithoutExtension(nombreOriginal);

        using var workbook = new XLWorkbook(rutaArchivo);
        foreach (var hoja in workbook.Worksheets)
        {
            var filasUsadas = hoja.RangeUsed();
            if (filasUsadas == null) continue;

            var encabezados = filasUsadas.Row(1).Cells()
                .Select(c => c.GetValue<string>())
                .ToList();

            foreach (var fila in filasUsadas.RowsUsed().Skip(1))
            {
                var partes = new List<string>();
                for (int col = 1; col <= encabezados.Count; col++)
                {
                    var valor = fila.Cell(col).GetValue<string>();
                    if (!string.IsNullOrWhiteSpace(valor))
                        partes.Add($"{encabezados[col - 1]}: {valor}");
                }

                if (partes.Count > 0)
                {
                    var textoFila = $"Registro de {nombreDocumento} (hoja {hoja.Name}): {string.Join(", ", partes)}";
                    resultado.Add((textoFila, $"{{\"hoja\": \"{hoja.Name}\", \"fila\": {fila.RowNumber()}}}"));
                }
            }
        }

        return Task.FromResult(resultado);
    }
}