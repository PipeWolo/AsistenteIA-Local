using AsistenteIA.Application.DTOs;
using AsistenteIA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AsistenteIA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DocumentosController : ControllerBase
{
    private readonly IDocumentoService _service;

    public DocumentosController(IDocumentoService service)
    {
        _service = service;
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [RequestSizeLimit(50_000_000)] // 50 MB máximo por archivo
    public async Task<IActionResult> Subir(IFormFile archivo, [FromForm] int departamentoId)
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        try
        {
            var resultado = await _service.SubirAsync(archivo, departamentoId, usuarioId);
            return Ok(resultado);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Listar()
    {
        // El Admin ve todos los documentos; un Usuario normal solo los de sus departamentos
        List<int>? filtroDepartamentos = null;

        if (!User.IsInRole("Admin"))
        {
            // TODO: en el módulo de Chat vamos a necesitar esto también.
            // Por ahora lo resolvemos leyendo los departamentos desde el token si los agregamos como claims,
            // o consultando a Usuario. Lo dejamos simple: el usuario ve solo documentos "Listos".
            filtroDepartamentos = new List<int>(); // se completa cuando conectemos con el perfil real del usuario
        }

        var lista = await _service.ListarAsync(filtroDepartamentos);
        return Ok(lista);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> ObtenerPorId(int id)
    {
        var documento = await _service.ObtenerPorIdAsync(id);
        if (documento == null) return NotFound();
        return Ok(documento);
    }

    [HttpGet("{id}/chunks")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> ObtenerChunks(int id)
    {
        var chunks = await _service.ObtenerChunksAsync(id);
        return Ok(chunks);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Eliminar(int id)
    {
        var eliminado = await _service.EliminarAsync(id);
        if (!eliminado) return NotFound();
        return NoContent();
    }

    [HttpGet("buscar")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> BuscarChunks([FromServices] IVectorSearchService vectorSearch, [FromQuery] string pregunta, [FromQuery] int topN = 5)
    {
        var resultados = await vectorSearch.BuscarChunksRelevantesAsync(pregunta, null, topN);
        return Ok(resultados);
    }

    [HttpPost("{id}/aprobar")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Aprobar(int id)
    {
        var ok = await _service.AprobarAsync(id);
        if (!ok) return NotFound();
        return NoContent();
    }

    [HttpPost("{id}/rechazar")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Rechazar(int id)
    {
        var ok = await _service.RechazarAsync(id);
        if (!ok) return NotFound();
        return NoContent();
    }

    [HttpPut("{id}/renombrar")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Renombrar(int id, RenombrarDocumentoRequest request)
    {
        var ok = await _service.RenombrarAsync(id, request.NuevoNombre);
        if (!ok) return NotFound();
        return NoContent();
    }
}