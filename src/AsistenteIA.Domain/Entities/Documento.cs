using AsistenteIA.Domain.Enums;

namespace AsistenteIA.Domain.Entities;

public class Documento
{
    public int Id { get; set; }
    public string NombreArchivo { get; set; } = string.Empty;      // nombre guardado en disco (con GUID)
    public string NombreOriginal { get; set; } = string.Empty;     // nombre con el que lo subió el usuario
    public TipoArchivo TipoArchivo { get; set; }
    public int DepartamentoId { get; set; }
    public Departamento Departamento { get; set; } = null!;
    public string RutaAlmacenamiento { get; set; } = string.Empty;
    public long TamanioBytes { get; set; }
    public int SubidoPorUsuarioId { get; set; }
    public Usuario SubidoPorUsuario { get; set; } = null!;
    public DateTime FechaSubida { get; set; } = DateTime.UtcNow;
    public EstadoDocumento Estado { get; set; } = EstadoDocumento.Procesando;
    public string? MensajeError { get; set; }
    public int CantidadChunks { get; set; }

    public ICollection<DocumentoChunk> Chunks { get; set; } = new List<DocumentoChunk>();

    public string? ResumenGenerado { get; set; }
    public string? NombreSugerido { get; set; }
    public string? CalidadDetectada { get; set; }   // "Buena" | "Regular" | "Mala"
    public string? Advertencias { get; set; }        // JSON: ["advertencia 1", "advertencia 2"]
}