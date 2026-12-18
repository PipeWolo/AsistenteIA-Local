using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Application.DTOs;

public record UsuarioResponse(
    int Id,
    string Nombre,
    string Email,
    string Rol,
    bool Activo,
    DateTime FechaCreacion,
    DateTime? UltimoLogin,
    List<DepartamentoResumen> Departamentos
);

public record DepartamentoResumen(int Id, string Nombre);

public record ActualizarUsuarioRequest(
    string Nombre,
    string Rol,
    bool Activo,
    List<int> DepartamentosIds
);

public record CambiarPasswordRequest(string PasswordActual, string PasswordNueva);
