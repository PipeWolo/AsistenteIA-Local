using AsistenteIA.Application.DTOs;
using AsistenteIA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AsistenteIA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var result = await _authService.LoginAsync(request.Email, request.Password);
        if (result == null) return Unauthorized("Credenciales inválidas");
        return Ok(result);
    }

    [HttpPost("usuarios")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CrearUsuario(CrearUsuarioRequest request)
    {
        var id = await _authService.CrearUsuarioAsync(request);
        return Ok(new { id });
    }

    [HttpGet("usuarios")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ListarUsuarios([FromQuery] bool incluirInactivos = false)
    {
        var lista = await _authService.ListarUsuariosAsync(incluirInactivos);
        return Ok(lista);
    }

    [HttpGet("usuarios/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ObtenerUsuario(int id)
    {
        var usuario = await _authService.ObtenerUsuarioPorIdAsync(id);
        if (usuario == null) return NotFound();
        return Ok(usuario);
    }

    [HttpPut("usuarios/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ActualizarUsuario(int id, ActualizarUsuarioRequest request)
    {
        var actualizado = await _authService.ActualizarUsuarioAsync(id, request);
        if (!actualizado) return NotFound();
        return NoContent();
    }

    [HttpDelete("usuarios/{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DesactivarUsuario(int id)
    {
        var desactivado = await _authService.DesactivarUsuarioAsync(id);
        if (!desactivado) return NotFound();
        return NoContent();
    }
}