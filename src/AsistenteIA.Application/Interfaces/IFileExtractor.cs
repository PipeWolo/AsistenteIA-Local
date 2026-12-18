using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Application.Interfaces;

public interface IFileExtractor
{
    Task<List<(string Contenido, string? Metadata)>> ExtraerAsync(string rutaArchivo, string nombreOriginal);
}
