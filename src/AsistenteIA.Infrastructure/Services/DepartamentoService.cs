using AsistenteIA.Application.DTOs;
using AsistenteIA.Application.Interfaces;
using AsistenteIA.Domain.Entities;
using AsistenteIA.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AsistenteIA.Infrastructure.Services;

public class DepartamentoService : IDepartamentoService
{
    private readonly AppDbContext _db;

    public DepartamentoService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<DepartamentoResponse>> ListarAsync(bool incluirInactivos = false)
    {
        var query = _db.Departamentos.AsQueryable();

        if (!incluirInactivos)
            query = query.Where(d => d.Activo);

        return await query
            .OrderBy(d => d.Nombre)
            .Select(d => new DepartamentoResponse(d.Id, d.Nombre, d.Descripcion, d.Activo, d.FechaCreacion))
            .ToListAsync();
    }

    public async Task<DepartamentoResponse?> ObtenerPorIdAsync(int id)
    {
        var d = await _db.Departamentos.FindAsync(id);
        if (d == null) return null;

        return new DepartamentoResponse(d.Id, d.Nombre, d.Descripcion, d.Activo, d.FechaCreacion);
    }

    public async Task<DepartamentoResponse> CrearAsync(CrearDepartamentoRequest request)
    {
        var existeNombre = await _db.Departamentos
            .AnyAsync(d => d.Nombre.ToLower() == request.Nombre.ToLower());

        if (existeNombre)
            throw new InvalidOperationException($"Ya existe un departamento con el nombre '{request.Nombre}'.");

        var departamento = new Departamento
        {
            Nombre = request.Nombre,
            Descripcion = request.Descripcion,
            Activo = true,
            FechaCreacion = DateTime.UtcNow
        };

        _db.Departamentos.Add(departamento);
        await _db.SaveChangesAsync();

        return new DepartamentoResponse(departamento.Id, departamento.Nombre, departamento.Descripcion, departamento.Activo, departamento.FechaCreacion);
    }

    public async Task<bool> ActualizarAsync(int id, ActualizarDepartamentoRequest request)
    {
        var departamento = await _db.Departamentos.FindAsync(id);
        if (departamento == null) return false;

        var existeOtroConMismoNombre = await _db.Departamentos
            .AnyAsync(d => d.Id != id && d.Nombre.ToLower() == request.Nombre.ToLower());

        if (existeOtroConMismoNombre)
            throw new InvalidOperationException($"Ya existe otro departamento con el nombre '{request.Nombre}'.");

        departamento.Nombre = request.Nombre;
        departamento.Descripcion = request.Descripcion;
        departamento.Activo = request.Activo;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool> EliminarAsync(int id)
    {
        var departamento = await _db.Departamentos.FindAsync(id);
        if (departamento == null) return false;

        // Soft delete: no borramos físicamente para no perder integridad
        // con Documentos/Usuarios que ya lo referencian.
        departamento.Activo = false;
        await _db.SaveChangesAsync();
        return true;
    }
}