using AsistenteIA.Application.DTOs;

namespace AsistenteIA.Application.Interfaces;

public interface IEsquemaService
{
    Task<List<TablaEsquema>> LeerEsquemaAsync(string connectionString);
}