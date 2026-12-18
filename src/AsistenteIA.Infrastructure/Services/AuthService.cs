using AsistenteIA.Application.DTOs;
using AsistenteIA.Application.Interfaces;
using AsistenteIA.Domain.Entities;
using AsistenteIA.Domain.Enums;
using AsistenteIA.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace AsistenteIA.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;

    public AuthService(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    public async Task<LoginResponse?> LoginAsync(string email, string password)
    {
        var usuario = await _db.Usuarios
            .Include(u => u.UsuarioDepartamentos)
            .FirstOrDefaultAsync(u => u.Email == email && u.Activo);

        if (usuario == null || !BCrypt.Net.BCrypt.Verify(password, usuario.PasswordHash))
            return null;

        usuario.UltimoLogin = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var token = GenerarToken(usuario);
        var deptIds = usuario.UsuarioDepartamentos.Select(ud => ud.DepartamentoId).ToList();

        return new LoginResponse(token, usuario.Nombre, usuario.Rol.ToString(), deptIds);
    }

    public async Task<int> CrearUsuarioAsync(CrearUsuarioRequest request)
    {
        var usuario = new Usuario
        {
            Nombre = request.Nombre,
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Rol = Enum.Parse<RolUsuario>(request.Rol),
        };

        usuario.UsuarioDepartamentos = request.DepartamentosIds
            .Select(id => new UsuarioDepartamento { DepartamentoId = id })
            .ToList();

        _db.Usuarios.Add(usuario);
        await _db.SaveChangesAsync();

        return usuario.Id;
    }

    private string GenerarToken(Usuario usuario)
    {
        var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
        new(ClaimTypes.Name, usuario.Nombre),
        new(ClaimTypes.Email, usuario.Email),
        new(ClaimTypes.Role, usuario.Rol.ToString()),
    };

        // Agregamos cada departamento como un claim propio, para no tener que
        // consultar la BD en cada request solo para saber a qué departamentos accede
        foreach (var ud in usuario.UsuarioDepartamentos)
        {
            claims.Add(new Claim("departamento", ud.DepartamentoId.ToString()));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(8),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public async Task<List<UsuarioResponse>> ListarUsuariosAsync(bool incluirInactivos = false)
    {
        var query = _db.Usuarios
            .Include(u => u.UsuarioDepartamentos)
            .ThenInclude(ud => ud.Departamento)
            .AsQueryable();

        if (!incluirInactivos)
            query = query.Where(u => u.Activo);

        var usuarios = await query.OrderBy(u => u.Nombre).ToListAsync();

        return usuarios.Select(MapearAUsuarioResponse).ToList();
    }

    public async Task<UsuarioResponse?> ObtenerUsuarioPorIdAsync(int id)
    {
        var usuario = await _db.Usuarios
            .Include(u => u.UsuarioDepartamentos)
            .ThenInclude(ud => ud.Departamento)
            .FirstOrDefaultAsync(u => u.Id == id);

        return usuario == null ? null : MapearAUsuarioResponse(usuario);
    }

    public async Task<bool> ActualizarUsuarioAsync(int id, ActualizarUsuarioRequest request)
    {
        var usuario = await _db.Usuarios
            .Include(u => u.UsuarioDepartamentos)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (usuario == null) return false;

        usuario.Nombre = request.Nombre;
        usuario.Rol = Enum.Parse<RolUsuario>(request.Rol);
        usuario.Activo = request.Activo;

        // Reemplazamos las asignaciones de departamentos por las nuevas
        _db.UsuarioDepartamentos.RemoveRange(usuario.UsuarioDepartamentos);
        usuario.UsuarioDepartamentos = request.DepartamentosIds
            .Select(deptId => new UsuarioDepartamento { UsuarioId = id, DepartamentoId = deptId })
            .ToList();

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> DesactivarUsuarioAsync(int id)
    {
        var usuario = await _db.Usuarios.FindAsync(id);
        if (usuario == null) return false;

        usuario.Activo = false;
        await _db.SaveChangesAsync();
        return true;
    }

    private static UsuarioResponse MapearAUsuarioResponse(Usuario u)
    {
        return new UsuarioResponse(
            u.Id,
            u.Nombre,
            u.Email,
            u.Rol.ToString(),
            u.Activo,
            u.FechaCreacion,
            u.UltimoLogin,
            u.UsuarioDepartamentos.Select(ud => new DepartamentoResumen(ud.Departamento.Id, ud.Departamento.Nombre)).ToList()
        );
    }
}