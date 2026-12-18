using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Domain.Entities;

public class FuenteDeDatosDepartamento
{
    public int FuenteDeDatosId { get; set; }
    public FuenteDeDatos FuenteDeDatos { get; set; } = null!;

    public int DepartamentoId { get; set; }
    public Departamento Departamento { get; set; } = null!;
}