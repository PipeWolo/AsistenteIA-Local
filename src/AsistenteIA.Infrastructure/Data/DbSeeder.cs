using AsistenteIA.Domain.Entities;
using AsistenteIA.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AsistenteIA.Infrastructure.Data;

public static class DbSeeder
{
    public static async Task SeedAdminAsync(AppDbContext db, IConfiguration config, ILogger logger)
    {
        // Aplica migraciones pendientes automáticamente (útil en dev)
        await db.Database.MigrateAsync();

        var existeAdmin = await db.Usuarios.AnyAsync(u => u.Rol == RolUsuario.Admin);
        if (existeAdmin)
        {
            logger.LogInformation("Ya existe al menos un usuario Admin. Se omite el seed.");
            return;
        }

        var email = config["SeedAdmin:Email"] ?? "admin@empresa.com";
        var password = config["SeedAdmin:Password"] ?? "Admin123!";
        var nombre = config["SeedAdmin:Nombre"] ?? "Administrador";

        var admin = new Usuario
        {
            Nombre = nombre,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Rol = RolUsuario.Admin,
            Activo = true,
            FechaCreacion = DateTime.UtcNow
        };

        db.Usuarios.Add(admin);
        await db.SaveChangesAsync();

        logger.LogWarning("Usuario Admin creado automáticamente -> Email: {Email} / Password: {Password}. CAMBIAR EN PRODUCCIÓN.", email, password);
    }
}