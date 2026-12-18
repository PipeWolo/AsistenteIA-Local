using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Application.Interfaces;

public enum TipoConsulta { Documentos, DatosEstructurados }

public interface IRouterService
{
    Task<TipoConsulta> ClasificarAsync(string pregunta, bool hayFuentesDeDatosDisponibles, TipoConsulta? tipoRespuestaAnterior = null);
}
