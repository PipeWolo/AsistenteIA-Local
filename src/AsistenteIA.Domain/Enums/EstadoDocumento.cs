using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Domain.Enums;

public enum EstadoDocumento
{
    Procesando = 1,
    Listo = 2,
    Error = 3,
    PendienteRevision = 4,
    Rechazado = 5
}
