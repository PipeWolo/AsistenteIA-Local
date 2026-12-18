using AsistenteIA.Api.Extensions;
using AsistenteIA.Application.DTOs;
using AsistenteIA.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Text.Json;

namespace AsistenteIA.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ChatController : ControllerBase
{
    private static readonly JsonSerializerOptions JsonOpciones = new(JsonSerializerDefaults.Web);

    private readonly IChatService _chatService;

    public ChatController(IChatService chatService)
    {
        _chatService = chatService;
    }

    [HttpPost("mensaje")]
    public async Task<IActionResult> EnviarMensaje(EnviarMensajeRequest request)
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var departamentos = User.ObtenerDepartamentosIds();
        var esAdmin = User.IsInRole("Admin");

        var respuesta = await _chatService.EnviarMensajeAsync(usuarioId, departamentos, esAdmin, request);
        return Ok(respuesta);
    }

    [HttpGet("conversaciones")]
    public async Task<IActionResult> ListarConversaciones()
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var lista = await _chatService.ListarConversacionesAsync(usuarioId);
        return Ok(lista);
    }

    [HttpGet("conversaciones/{id}")]
    public async Task<IActionResult> ObtenerConversacion(int id)
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var conversacion = await _chatService.ObtenerConversacionAsync(id, usuarioId);
        if (conversacion == null) return NotFound();
        return Ok(conversacion);
    }

    [HttpPost("mensaje/stream")]
    public async Task EnviarMensajeStream(EnviarMensajeRequest request, CancellationToken cancellationToken)
    {
        var usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var departamentos = User.ObtenerDepartamentosIds();
        var esAdmin = User.IsInRole("Admin");

        Response.Headers.Append("Content-Type", "text/event-stream");
        Response.Headers.Append("Cache-Control", "no-cache");
        Response.Headers.Append("X-Accel-Buffering", "no");

        await foreach (var evento in _chatService.EnviarMensajeStreamAsync(usuarioId, departamentos, esAdmin, request, cancellationToken))
        {
            var (tipo, data) = evento switch
            {
                StreamEstado estado => ("estado", JsonSerializer.Serialize(estado, JsonOpciones)),
                StreamInicio ini => ("inicio", JsonSerializer.Serialize(ini, JsonOpciones)),
                StreamFragmento frag => ("fragmento", JsonSerializer.Serialize(frag, JsonOpciones)),
                StreamFin fin => ("fin", JsonSerializer.Serialize(fin, JsonOpciones)),
                _ => ("desconocido", "{}")
            };

            await Response.WriteAsync($"event: {tipo}\ndata: {data}\n\n", cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }
}