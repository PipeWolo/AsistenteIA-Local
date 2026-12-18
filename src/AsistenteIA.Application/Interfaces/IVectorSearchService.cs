using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Application.Interfaces;

public interface IVectorSearchService
{
    Task<List<ChunkConSimilitud>> BuscarChunksRelevantesAsync(string pregunta, List<int>? departamentosIds, int topN = 5);
}

public record ChunkConSimilitud(int ChunkId, int DocumentoId, string DocumentoNombre, string Contenido, string? Metadata, float Similitud);