using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Domain.Entities;

public class FuenteDeDatos
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;              // "Base de Ventas Softland"
    public Enums.MotorBaseDatos Motor { get; set; }
    public string ConnectionStringEncriptado { get; set; } = string.Empty;
    public string? EsquemaCacheado { get; set; }                    // JSON con tablas/columnas, se regenera al sincronizar
    public DateTime? FechaUltimaSincronizacion { get; set; }
    public bool Activo { get; set; } = true;
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;

    public ICollection<FuenteDeDatosDepartamento> Departamentos { get; set; } = new List<FuenteDeDatosDepartamento>();
}