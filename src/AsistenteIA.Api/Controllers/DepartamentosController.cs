using AsistenteIA.Application.DTOs;
using AsistenteIA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AsistenteIA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize] // requiere estar logueado para cualquier endpoint de este controller
public class DepartamentosController : ControllerBase
{
    private readonly IDepartamentoService _service;

    public DepartamentosController(IDepartamentoService service)
    {
        _service = service;
    }

    // Cualquier usuario autenticado puede listar (lo necesita, por ejemplo,
    // para mostrarle al admin el combo al subir un documento o crear un usuario)
    [HttpGet]
    public async Task<IActionResult> Listar([FromQuery] bool incluirInactivos = false)
    {
        // Solo el Admin puede pedir inactivos
        if (incluirInactivos && !User.IsInRole("Admin"))
            incluirInactivos = false;

        var lista = await _service.ListarAsync(incluirInactivos);
        return Ok(lista);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> ObtenerPorId(int id)
    {
        var departamento = await _service.ObtenerPorIdAsync(id);
        if (departamento == null) return NotFound();
        return Ok(departamento);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Crear(CrearDepartamentoRequest request)
    {
        try
        {
            var creado = await _service.CrearAsync(request);
            return CreatedAtAction(nameof(ObtenerPorId), new { id = creado.Id }, creado);
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { mensaje = ex.Message });
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Actualizar(int id, ActualizarDepartamentoRequest request)
    {
        try
        {
            var actualizado = await _service.ActualizarAsync(id, request);
            if (!actualizado) return NotFound();
            return NoContent();
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { mensaje = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var eliminado = await _service.EliminarAsync(id);
        if (!eliminado) return NotFound();
        return NoContent();
    }
}