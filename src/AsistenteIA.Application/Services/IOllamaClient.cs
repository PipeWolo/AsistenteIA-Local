using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Application.Interfaces;

public record MensajeChat(string Rol, string Contenido); // Rol: "system", "user", "assistant"

public interface IOllamaClient
{
    Task PrecargarModelosAsync();
    Task<float[]> GenerarEmbeddingAsync(string texto);
    //IAsyncEnumerable<string> GenerarRespuestaStreamAsync(List<MensajeChat> mensajes, string? modeloOverride = null, CancellationToken cancellationToken = default);
    
    string ObtenerModeloRouter();

    IAsyncEnumerable<string> GenerarRespuestaStreamAsync(
    List<MensajeChat> mensajes,
    string? modeloOverride = null,
    CancellationToken cancellationToken = default,
    bool formatoJson = false);
}