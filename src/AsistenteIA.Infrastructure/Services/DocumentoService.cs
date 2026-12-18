using AsistenteIA.Application.DTOs;
using AsistenteIA.Application.Interfaces;
using AsistenteIA.Application.Services;
using AsistenteIA.Domain.Entities;
using AsistenteIA.Domain.Enums;
using AsistenteIA.Infrastructure.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;

namespace AsistenteIA.Infrastructure.Services;

public class DocumentoService : IDocumentoService
{
    private readonly AppDbContext _db;
    private readonly IConfiguration _config;
    private readonly ILogger<DocumentoService> _logger;
    private readonly IServiceProvider _serviceProvider;

    private static readonly Dictionary<string, TipoArchivo> ExtensionesPermitidas = new()
    {
        { ".pdf", TipoArchivo.PDF },
        { ".docx", TipoArchivo.DOCX },
        { ".xlsx", TipoArchivo.XLSX }
    };

    public DocumentoService(AppDbContext db, IConfiguration config, ILogger<DocumentoService> logger, IServiceProvider serviceProvider)
    {
        _db = db;
        _config = config;
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    public async Task<DocumentoResponse> SubirAsync(IFormFile archivo, int departamentoId, int usuarioId)
    {
        var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (!ExtensionesPermitidas.TryGetValue(extension, out var tipoArchivo))
            throw new InvalidOperationException($"Tipo de archivo no soportado: {extension}. Solo se permiten PDF, DOCX y XLSX.");

        var departamento = await _db.Departamentos.FindAsync(departamentoId);
        if (departamento == null)
            throw new InvalidOperationException("El departamento indicado no existe.");

        var carpetaAlmacenamiento = _config["Almacenamiento:RutaDocumentos"] ?? "storage/documentos";
        Directory.CreateDirectory(carpetaAlmacenamiento);

        var nombreGuardado = $"{Guid.NewGuid()}{extension}";
        var rutaCompleta = Path.Combine(carpetaAlmacenamiento, nombreGuardado);

        using (var stream = new FileStream(rutaCompleta, FileMode.Create))
        {
            await archivo.CopyToAsync(stream);
        }

        var documento = new Documento
        {
            NombreArchivo = nombreGuardado,
            NombreOriginal = archivo.FileName,
            TipoArchivo = tipoArchivo,
            DepartamentoId = departamentoId,
            RutaAlmacenamiento = rutaCompleta,
            TamanioBytes = archivo.Length,
            SubidoPorUsuarioId = usuarioId,
            Estado = EstadoDocumento.Procesando
        };

        _db.Documentos.Add(documento);
        await _db.SaveChangesAsync();

        // Disparamos el procesamiento en background para no bloquear la respuesta HTTP.
        // Creamos un scope propio porque este Task sigue vivo después de que termine el request.
        _ = Task.Run(() => ProcesarDocumentoAsync(documento.Id));

        return await MapearAResponseAsync(documento);
    }

    private async Task ProcesarDocumentoAsync(int documentoId)
    {
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ollama = scope.ServiceProvider.GetRequiredService<IOllamaClient>();
        var analisisService = scope.ServiceProvider.GetRequiredService<IAnalisisDocumentoService>(); // NUEVO
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<DocumentoService>>();

        var documento = await db.Documentos.FindAsync(documentoId);
        if (documento == null) return;

        try
        {
            IFileExtractor extractor = documento.TipoArchivo switch
            {
                TipoArchivo.PDF => new FileExtractors.PdfExtractor(),
                TipoArchivo.DOCX => new FileExtractors.WordExtractor(),
                TipoArchivo.XLSX => new FileExtractors.ExcelExtractor(),
                _ => throw new InvalidOperationException("Tipo de archivo no soportado")
            };

            var bloques = await extractor.ExtraerAsync(documento.RutaAlmacenamiento, documento.NombreOriginal);

            int orden = 0;
            var textoCompletoParaAnalisis = new StringBuilder(); // NUEVO: acumulamos una muestra

            foreach (var (contenido, metadata) in bloques)
            {
                if (textoCompletoParaAnalisis.Length < 3000) // guardamos solo una muestra, no hace falta todo
                    textoCompletoParaAnalisis.Append(contenido).Append('\n');

                var subChunks = ChunkingService.DividirEnChunks(contenido);
                foreach (var texto in subChunks)
                {
                    var vector = await ollama.GenerarEmbeddingAsync(texto);
                    db.DocumentoChunks.Add(new DocumentoChunk
                    {
                        DocumentoId = documento.Id,
                        Contenido = texto,
                        NumeroOrden = orden++,
                        Metadata = metadata,
                        Embedding = EmbeddingConverter.AByte(vector)
                    });
                }
            }

            documento.CantidadChunks = orden;

            // NUEVO: análisis de calidad
            var muestra = textoCompletoParaAnalisis.ToString();
            if (string.IsNullOrWhiteSpace(muestra))
            {
                // Si no se extrajo NADA de texto, ni vale la pena llamar al LLM — es obviamente "Mala" calidad
                documento.CalidadDetectada = "Mala";
                documento.Advertencias = JsonSerializer.Serialize(new List<string>
            {
                "No se pudo extraer texto legible de este archivo. Puede estar vacío, corrupto, o ser un escaneo sin texto reconocible."
            });
            }
            else
            {
                var analisis = await analisisService.AnalizarAsync(documento.NombreOriginal, muestra.Length > 3000 ? muestra[..3000] : muestra);
                documento.ResumenGenerado = analisis.Resumen;
                documento.NombreSugerido = analisis.NombreSugerido;
                documento.CalidadDetectada = analisis.Calidad;
                documento.Advertencias = JsonSerializer.Serialize(analisis.Advertencias);
            }

            // CAMBIO CLAVE: ya no pasa directo a "Listo" — queda pendiente de aprobación del Admin
            documento.Estado = EstadoDocumento.PendienteRevision;

            await db.SaveChangesAsync();
            logger.LogInformation("Documento {Id} procesado y pendiente de revisión.", documento.Id);
        }
        catch (Exception ex)
        {
            documento.Estado = EstadoDocumento.Error;
            documento.MensajeError = ex.Message;
            await db.SaveChangesAsync();
            logger.LogError(ex, "Error procesando documento {Id}.", documento.Id);
        }
    }
    public async Task<List<DocumentoResponse>> ListarAsync(List<int>? departamentosIds = null)
    {
        var query = _db.Documentos.Include(d => d.Departamento).AsQueryable();

        if (departamentosIds != null)
            query = query.Where(d => departamentosIds.Contains(d.DepartamentoId));

        var documentos = await query.OrderByDescending(d => d.FechaSubida).ToListAsync();
        return documentos.Select(MapearAResponse).ToList();
    }

    public async Task<DocumentoResponse?> ObtenerPorIdAsync(int id)
    {
        var documento = await _db.Documentos.Include(d => d.Departamento).FirstOrDefaultAsync(d => d.Id == id);
        return documento == null ? null : MapearAResponse(documento);
    }

    public async Task<List<ChunkResponse>> ObtenerChunksAsync(int documentoId)
    {
        return await _db.DocumentoChunks
            .Where(c => c.DocumentoId == documentoId)
            .OrderBy(c => c.NumeroOrden)
            .Select(c => new ChunkResponse(c.Id, c.Contenido, c.NumeroOrden, c.Metadata))
            .ToListAsync();
    }

    public async Task<bool> EliminarAsync(int id)
    {
        var documento = await _db.Documentos.FindAsync(id);
        if (documento == null) return false;

        // Borramos el archivo físico además del registro (los chunks se van en cascada)
        if (File.Exists(documento.RutaAlmacenamiento))
            File.Delete(documento.RutaAlmacenamiento);

        _db.Documentos.Remove(documento);
        await _db.SaveChangesAsync();
        return true;
    }

    private static DocumentoResponse MapearAResponse(Documento d) => new(
        d.Id, d.NombreOriginal, d.TipoArchivo.ToString(), d.DepartamentoId, d.Departamento.Nombre,
        d.TamanioBytes, d.FechaSubida, d.Estado.ToString(), d.MensajeError, d.CantidadChunks,
        d.ResumenGenerado, d.NombreSugerido, d.CalidadDetectada,
        string.IsNullOrEmpty(d.Advertencias) ? new List<string>() : JsonSerializer.Deserialize<List<string>>(d.Advertencias)!
    );

    private async Task<DocumentoResponse> MapearAResponseAsync(Documento d)
    {
        await _db.Entry(d).Reference(x => x.Departamento).LoadAsync();
        return MapearAResponse(d);
    }

    public async Task<bool> AprobarAsync(int id)
    {
        var documento = await _db.Documentos.FindAsync(id);
        if (documento == null) return false;

        documento.Estado = EstadoDocumento.Listo;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RechazarAsync(int id)
    {
        var documento = await _db.Documentos.FindAsync(id);
        if (documento == null) return false;

        documento.Estado = EstadoDocumento.Rechazado;
        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RenombrarAsync(int id, string nuevoNombre)
    {
        var documento = await _db.Documentos.FindAsync(id);
        if (documento == null) return false;

        documento.NombreOriginal = nuevoNombre;
        await _db.SaveChangesAsync();
        return true;
    }
}