using AsistenteIA.Domain.Enums;

namespace AsistenteIA.Domain.Entities;

public class Mensaje
{
    public int Id { get; set; }
    public int ConversacionId { get; set; }
    public Conversacion Conversacion { get; set; } = null!;
    public RolMensaje Rol { get; set; }
    public string Contenido { get; set; } = string.Empty;
    public DateTime FechaEnvio { get; set; } = DateTime.UtcNow;
    public string? ChunksUtilizados { get; set; }   // JSON: [{ "documentoId": 8, "documentoNombre": "...", "similitud": 0.72 }]
    public int? TiempoRespuestaMs { get; set; }
}