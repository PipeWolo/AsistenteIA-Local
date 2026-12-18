using AsistenteIA.Application.DTOs;
using AsistenteIA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AsistenteIA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class FuentesDeDatosController : ControllerBase
{
    private readonly IFuenteDeDatosService _service;

    public FuentesDeDatosController(IFuenteDeDatosService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> Crear(CrearFuenteDeDatosRequest request)
    {
        try
        {
            var creada = await _service.CrearAsync(request);
            return Ok(creada);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        var lista = await _service.ListarAsync();
        return Ok(lista);
    }

    [HttpPost("{id}/sincronizar")]
    public async Task<IActionResult> Sincronizar(int id)
    {
        var ok = await _service.SincronizarEsquemaAsync(id);
        if (!ok) return NotFound();
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var ok = await _service.EliminarAsync(id);
        if (!ok) return NotFound();
        return NoContent();
    }

    [HttpGet("{id}/probar-consulta")]
    public async Task<IActionResult> ProbarConsulta(int id, [FromServices] ITextToSqlService textToSql, [FromQuery] string pregunta)
    {
        var resultado = await textToSql.ConsultarAsync(id, pregunta);
        return Ok(resultado);
    }
}