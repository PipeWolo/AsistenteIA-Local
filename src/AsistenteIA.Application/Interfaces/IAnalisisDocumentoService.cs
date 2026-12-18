using AsistenteIA.Application.DTOs;

namespace AsistenteIA.Application.Interfaces;

public interface IAnalisisDocumentoService
{
    Task<AnalisisCalidadDocumento> AnalizarAsync(string nombreArchivo, string muestraTexto);
}