using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Application.DTOs;

public enum MotivoFalloSql
{
    NoDisponible,
    RechazoSeguridad,
    ErrorEjecucion,
    ConfiguracionInvalida
}

public record ResultadoConsultaSql(
    bool Exitoso,
    string? SqlGenerado,
    List<Dictionary<string, object?>>? Filas,
    string? MensajeError,
    MotivoFalloSql? Motivo = null
);