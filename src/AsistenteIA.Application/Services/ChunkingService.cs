using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Application.Services;

public static class ChunkingService
{

    private const int TamanioChunk = 1000;      // caracteres aprox por chunk
    private const int Overlap = 150;             // caracteres de solapamiento entre chunks

    public static List<string> DividirEnChunks(string texto)
    {
        var chunks = new List<string>();
        if (string.IsNullOrWhiteSpace(texto)) return chunks;

        int inicio = 0;
        while (inicio < texto.Length)
        {
            int longitud = Math.Min(TamanioChunk, texto.Length - inicio);
            chunks.Add(texto.Substring(inicio, longitud));

            if (inicio + longitud >= texto.Length) break;
            inicio += TamanioChunk - Overlap;
        }

        return chunks;
    }
}
