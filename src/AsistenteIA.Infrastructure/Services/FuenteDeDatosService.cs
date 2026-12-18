using AsistenteIA.Application.DTOs;
using AsistenteIA.Application.Interfaces;
using AsistenteIA.Domain.Entities;
using AsistenteIA.Domain.Enums;
using AsistenteIA.Infrastructure.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace AsistenteIA.Infrastructure.Services;

public class FuenteDeDatosService : IFuenteDeDatosService
{
    private readonly AppDbContext _db;
    private readonly IEncriptacionService _encriptacion;
    private readonly IEsquemaService _esquemaService;

    public FuenteDeDatosService(AppDbContext db, IEncriptacionService encriptacion, IEsquemaService esquemaService)
    {
        _db = db;
        _encriptacion = encriptacion;
        _esquemaService = esquemaService;
    }

    public async Task<bool> ProbarConexionAsync(string connectionString)
    {
        try
        {
            using var conexion = new SqlConnection(connectionString);
            await conexion.OpenAsync();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<FuenteDeDatosResponse> CrearAsync(CrearFuenteDeDatosRequest request)
    {
        var conexionValida = await ProbarConexionAsync(request.ConnectionString);
        if (!conexionValida)
            throw new InvalidOperationException("No se pudo conectar con el connection string proporcionado. Verificá los datos.");

        var fuente = new FuenteDeDatos
        {
            Nombre = request.Nombre,
            Motor = MotorBaseDatos.SqlServer,
            ConnectionStringEncriptado = _encriptacion.Encriptar(request.ConnectionString),
            Activo = true
        };

        fuente.Departamentos = request.DepartamentosIds
            .Select(id => new FuenteDeDatosDepartamento { DepartamentoId = id })
            .ToList();

        _db.FuentesDeDatos.Add(fuente);
        await _db.SaveChangesAsync();

        // Sincronizamos el esquema inmediatamente al crear, para que quede lista para usar
        await SincronizarEsquemaAsync(fuente.Id);

        return await MapearAResponseAsync(fuente.Id);
    }

    public async Task<bool> SincronizarEsquemaAsync(int id)
    {
        var fuente = await _db.FuentesDeDatos.FindAsync(id);
        if (fuente == null) return false;

        var connectionString = _encriptacion.Desencriptar(fuente.ConnectionStringEncriptado);
        var tablas = await _esquemaService.LeerEsquemaAsync(connectionString);

        fuente.EsquemaCacheado = JsonSerializer.Serialize(tablas);
        fuente.FechaUltimaSincronizacion = DateTime.UtcNow;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<List<FuenteDeDatosResponse>> ListarAsync()
    {
        var fuentes = await _db.FuentesDeDatos
            .Include(f => f.Departamentos).ThenInclude(fd => fd.Departamento)
            .ToListAsync();

        return fuentes.Select(MapearAResponse).ToList();
    }

    public async Task<bool> EliminarAsync(int id)
    {
        var fuente = await _db.FuentesDeDatos.FindAsync(id);
        if (fuente == null) return false;

        _db.FuentesDeDatos.Remove(fuente);
        await _db.SaveChangesAsync();
        return true;
    }

    private async Task<FuenteDeDatosResponse> MapearAResponseAsync(int id)
    {
        var fuente = await _db.FuentesDeDatos
            .Include(f => f.Departamentos).ThenInclude(fd => fd.Departamento)
            .FirstAsync(f => f.Id == id);

        return MapearAResponse(fuente);
    }

    private static FuenteDeDatosResponse MapearAResponse(FuenteDeDatos f)
    {
        var tablas = string.IsNullOrEmpty(f.EsquemaCacheado)
            ? new List<string>()
            : JsonSerializer.Deserialize<List<TablaEsquema>>(f.EsquemaCacheado)!.Select(t => t.Nombre).ToList();

        return new FuenteDeDatosResponse(
            f.Id, f.Nombre, f.Motor.ToString(), f.FechaUltimaSincronizacion, f.Activo,
            tablas, f.Departamentos.Select(d => d.Departamento.Nombre).ToList()
        );
    }

    public async Task<List<int>> ObtenerFuentesPorDepartamentosAsync(List<int> departamentosIds)
    {
        if (departamentosIds.Count == 0) return new List<int>();

        return await _db.FuenteDeDatosDepartamentos
            .Where(fd => departamentosIds.Contains(fd.DepartamentoId) && fd.FuenteDeDatos.Activo)
            .Select(fd => fd.FuenteDeDatosId)
            .Distinct()
            .ToListAsync();
    }
}