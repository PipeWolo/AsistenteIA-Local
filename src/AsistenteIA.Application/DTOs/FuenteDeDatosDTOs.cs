using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Application.DTOs;

public record ColumnaEsquema(string Nombre, string Tipo, bool EsNullable);
public record TablaEsquema(string Nombre, List<ColumnaEsquema> Columnas);

public record CrearFuenteDeDatosRequest(string Nombre, string ConnectionString, List<int> DepartamentosIds);

public record FuenteDeDatosResponse(
    int Id, string Nombre, string Motor, DateTime? FechaUltimaSincronizacion,
    bool Activo, List<string> Tablas, List<string> Departamentos
);