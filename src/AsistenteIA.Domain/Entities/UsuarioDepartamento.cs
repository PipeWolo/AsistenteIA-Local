using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Domain.Entities;

public class UsuarioDepartamento
{
    public int UsuarioId { get; set; }
    public Usuario Usuario { get; set; } = null!;

    public int DepartamentoId { get; set; }
    public Departamento Departamento { get; set; } = null!;
}
