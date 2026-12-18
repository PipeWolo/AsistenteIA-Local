using AsistenteIA.Application.DTOs;

namespace AsistenteIA.Application.Interfaces;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(string email, string password);
    Task<int> CrearUsuarioAsync(CrearUsuarioRequest request);
    Task<List<UsuarioResponse>> ListarUsuariosAsync(bool incluirInactivos = false);
    Task<UsuarioResponse?> ObtenerUsuarioPorIdAsync(int id);
    Task<bool> ActualizarUsuarioAsync(int id, ActualizarUsuarioRequest request);
    Task<bool> DesactivarUsuarioAsync(int id);
}