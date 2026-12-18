using AsistenteIA.Application.DTOs;

namespace AsistenteIA.Application.Interfaces;

public interface ITextToSqlService
{
    Task<ResultadoConsultaSql> ConsultarAsync(int fuenteDeDatosId, string pregunta, List<MensajeChat>? historial = null);
}