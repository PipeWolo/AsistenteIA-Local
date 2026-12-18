using System;
using System.Collections.Generic;
using System.Text;

namespace AsistenteIA.Application.DTOs;

public record LoginRequest(string Email, string Password);
public record LoginResponse(string Token, string Nombre, string Rol, List<int> DepartamentosIds);
public record CrearUsuarioRequest(string Nombre, string Email, string Password, string Rol, List<int> DepartamentosIds);