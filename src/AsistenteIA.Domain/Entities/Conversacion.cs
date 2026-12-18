using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Domain.Entities;

public class Conversacion
{
    public int Id { get; set; }
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;
    public string Titulo { get; set; } = "Nueva conversación";
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
    public DateTime FechaUltimaActividad { get; set; } = DateTime.UtcNow;

    public ICollection<Mensaje> Mensajes { get; set; } = new List<Mensaje>();
}
