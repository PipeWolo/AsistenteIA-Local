using AsistenteIA.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AsistenteIA.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Departamento> Departamentos => Set<Departamento>();
    public DbSet<UsuarioDepartamento> UsuarioDepartamentos => Set<UsuarioDepartamento>();
    public DbSet<Documento> Documentos => Set<Documento>();
    public DbSet<DocumentoChunk> DocumentoChunks => Set<DocumentoChunk>();
    public DbSet<Conversacion> Conversaciones => Set<Conversacion>();
    public DbSet<Mensaje> Mensajes => Set<Mensaje>();
    public DbSet<FuenteDeDatos> FuentesDeDatos => Set<FuenteDeDatos>();
    public DbSet<FuenteDeDatosDepartamento> FuenteDeDatosDepartamentos => Set<FuenteDeDatosDepartamento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(e =>
        {
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Rol).HasConversion<string>();
        });

        modelBuilder.Entity<UsuarioDepartamento>(e =>
        {
            e.HasKey(ud => new { ud.UsuarioId, ud.DepartamentoId });

            e.HasOne(ud => ud.Usuario)
                .WithMany(u => u.UsuarioDepartamentos)
                .HasForeignKey(ud => ud.UsuarioId);

            e.HasOne(ud => ud.Departamento)
                .WithMany(d => d.UsuarioDepartamentos)
                .HasForeignKey(ud => ud.DepartamentoId);
        });

        modelBuilder.Entity<Documento>(e =>
        {
            e.Property(d => d.TipoArchivo).HasConversion<string>();
            e.Property(d => d.Estado).HasConversion<string>();

            e.HasOne(d => d.Departamento)
                .WithMany()
                .HasForeignKey(d => d.DepartamentoId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(d => d.SubidoPorUsuario)
                .WithMany()
                .HasForeignKey(d => d.SubidoPorUsuarioId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<DocumentoChunk>(e =>
        {
            e.HasOne(c => c.Documento)
                .WithMany(d => d.Chunks)
                .HasForeignKey(c => c.DocumentoId)
                .OnDelete(DeleteBehavior.Cascade);

            e.Property(c => c.Contenido).HasColumnType("nvarchar(max)");
        });

        modelBuilder.Entity<Conversacion>(e =>
        {
            e.HasOne(c => c.Usuario)
                .WithMany()
                .HasForeignKey(c => c.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Mensaje>(e =>
        {
            e.Property(m => m.Rol).HasConversion<string>();
            e.Property(m => m.Contenido).HasColumnType("nvarchar(max)");

            e.HasOne(m => m.Conversacion)
                .WithMany(c => c.Mensajes)
                .HasForeignKey(m => m.ConversacionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<FuenteDeDatos>(e =>
        {
            e.Property(f => f.Motor).HasConversion<string>();
            e.Property(f => f.EsquemaCacheado).HasColumnType("nvarchar(max)");
            e.Property(f => f.ConnectionStringEncriptado).HasColumnType("nvarchar(max)");
        });

        modelBuilder.Entity<FuenteDeDatosDepartamento>(e =>
        {
            e.HasKey(fd => new { fd.FuenteDeDatosId, fd.DepartamentoId });
            e.HasOne(fd => fd.FuenteDeDatos).WithMany(f => f.Departamentos).HasForeignKey(fd => fd.FuenteDeDatosId);
            e.HasOne(fd => fd.Departamento).WithMany().HasForeignKey(fd => fd.DepartamentoId);
        });
    }
}