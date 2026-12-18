using AsistenteIA.Application.Interfaces;
using AsistenteIA.Application.Services;
using AsistenteIA.Domain.Enums;
using AsistenteIA.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AsistenteIA.Infrastructure.Services;

public class VectorSearchService : IVectorSearchService
{
    private readonly AppDbContext _db;
    private readonly IOllamaClient _ollama;

    public VectorSearchService(AppDbContext db, IOllamaClient ollama)
    {
        _db = db;
        _ollama = ollama;
    }

    public async Task<List<ChunkConSimilitud>> BuscarChunksRelevantesAsync(string pregunta, List<int>? departamentosIds, int topN = 5)
    {
        var vectorPregunta = await _ollama.GenerarEmbeddingAsync(pregunta);

        var query = _db.DocumentoChunks
            .Include(c => c.Documento)
            .Where(c => c.Documento.Estado == EstadoDocumento.Listo && c.Embedding != null)
            .AsQueryable();

        if (departamentosIds != null)
            query = query.Where(c => departamentosIds.Contains(c.Documento.DepartamentoId));

        // Traemos a memoria porque SQL Server (sin pgvector/vector nativo) no puede calcular
        // similitud coseno en la query. Para el volumen del MVP esto es aceptable.
        var chunks = await query.ToListAsync();

        var resultados = chunks
            .Select(c => new ChunkConSimilitud(
                c.Id,
                c.DocumentoId,
                c.Documento.NombreOriginal,
                c.Contenido,
                c.Metadata,
                EmbeddingConverter.SimilitudCoseno(vectorPregunta, EmbeddingConverter.AFloatArray(c.Embedding!))
            ))
            .OrderByDescending(r => r.Similitud)
            .Take(topN)
            .ToList();

        return resultados;
    }
}