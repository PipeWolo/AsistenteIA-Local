using AsistenteIA.Application.DTOs;

namespace AsistenteIA.Application.Interfaces;

public interface IChatService
{
    Task<MensajeResponse> EnviarMensajeAsync(int usuarioId, List<int> departamentosUsuario, bool esAdmin, EnviarMensajeRequest request);
    IAsyncEnumerable<StreamEvento> EnviarMensajeStreamAsync(int usuarioId, List<int> departamentosUsuario, bool esAdmin, EnviarMensajeRequest request, CancellationToken cancellationToken = default);
    Task<List<ConversacionResumen>> ListarConversacionesAsync(int usuarioId);
    Task<ConversacionCompleta?> ObtenerConversacionAsync(int conversacionId, int usuarioId);
}