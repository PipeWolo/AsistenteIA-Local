using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Application.DTOs;

//public record DocumentoResponse(
//    int Id,
//    string NombreOriginal,
//    string TipoArchivo,
//    int DepartamentoId,
//    string DepartamentoNombre,
//    long TamanioBytes,
//    DateTime FechaSubida,
//    string Estado,
//    string? MensajeError,
//    int CantidadChunks,
//    string? resumenGenerado);

public record DocumentoResponse(
    int Id, string NombreOriginal, string TipoArchivo, int DepartamentoId, string DepartamentoNombre,
    long TamanioBytes, DateTime FechaSubida, string Estado, string? MensajeError, int CantidadChunks,
    string? ResumenGenerado, string? NombreSugerido, string? CalidadDetectada, List<string> Advertencias
);

public record ChunkResponse(int Id, string Contenido, int NumeroOrden, string? Metadata);

public record AnalisisCalidadDocumento(
    string? Resumen, string? NombreSugerido, string Calidad, List<string> Advertencias
);

public record RenombrarDocumentoRequest(string NuevoNombre);
