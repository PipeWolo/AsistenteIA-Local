using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Application.DTOs;

public record DepartamentoResponse(int Id, string Nombre, string? Descripcion, bool Activo, DateTime FechaCreacion);
public record CrearDepartamentoRequest(string Nombre, string? Descripcion);
public record ActualizarDepartamentoRequest(string Nombre, string? Descripcion, bool Activo);
