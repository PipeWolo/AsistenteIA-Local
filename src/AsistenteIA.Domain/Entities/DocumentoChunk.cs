using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Domain.Entities;

public class DocumentoChunk
{
    public int Id { get; set; }
    public int DocumentoId { get; set; }
    public Documento Documento { get; set; } = null!;
    public string Contenido { get; set; } = string.Empty;
    public int NumeroOrden { get; set; }
    public string? Metadata { get; set; }   // JSON: { "pagina": 3 } o { "hoja": "Ventas", "fila": 10 }

    // Lo dejamos preparado para el siguiente paso (embeddings), sin usarlo todavía
    public byte[]? Embedding { get; set; }
}
