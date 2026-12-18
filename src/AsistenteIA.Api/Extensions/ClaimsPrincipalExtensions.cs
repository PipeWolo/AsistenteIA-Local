using System.Security.Claims;

namespace AsistenteIA.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static List<int> ObtenerDepartamentosIds(this ClaimsPrincipal user)
    {
        return user.FindAll("departamento")
            .Select(c => int.Parse(c.Value))
            .ToList();
    }
}