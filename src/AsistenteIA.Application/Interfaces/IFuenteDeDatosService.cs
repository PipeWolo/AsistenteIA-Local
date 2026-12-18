using AsistenteIA.Application.DTOs;

namespace AsistenteIA.Application.Interfaces;

public interface IFuenteDeDatosService
{
    Task<FuenteDeDatosResponse> CrearAsync(CrearFuenteDeDatosRequest request);
    Task<List<FuenteDeDatosResponse>> ListarAsync();
    Task<bool> SincronizarEsquemaAsync(int id);
    Task<bool> ProbarConexionAsync(string connectionString);
    Task<bool> EliminarAsync(int id);
    Task<List<int>> ObtenerFuentesPorDepartamentosAsync(List<int> departamentosIds);
}