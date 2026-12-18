using AsistenteIA.Application.DTOs;

namespace AsistenteIA.Application.Interfaces;

public interface IDepartamentoService
{
    Task<List<DepartamentoResponse>> ListarAsync(bool incluirInactivos = false);
    Task<DepartamentoResponse?> ObtenerPorIdAsync(int id);
    Task<DepartamentoResponse> CrearAsync(CrearDepartamentoRequest request);
    Task<bool> ActualizarAsync(int id, ActualizarDepartamentoRequest request);
    Task<bool> EliminarAsync(int id);
}