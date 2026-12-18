using AsistenteIA.Application.DTOs;
using Microsoft.AspNetCore.Http;

namespace AsistenteIA.Application.Interfaces;

public interface IDocumentoService
{
    Task<DocumentoResponse> SubirAsync(IFormFile archivo, int departamentoId, int usuarioId);
    Task<List<DocumentoResponse>> ListarAsync(List<int>? departamentosIds = null);
    Task<DocumentoResponse?> ObtenerPorIdAsync(int id);
    Task<List<ChunkResponse>> ObtenerChunksAsync(int documentoId);
    Task<bool> EliminarAsync(int id);
    Task<bool> AprobarAsync(int id);
    Task<bool> RechazarAsync(int id);
    Task<bool> RenombrarAsync(int id, string nuevoNombre);
}