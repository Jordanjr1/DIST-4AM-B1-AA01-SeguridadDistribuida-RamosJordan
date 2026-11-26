using Microsoft.EntityFrameworkCore;
using Usuarios.Api.Data.Entities;

namespace Usuarios.Api.Data;

public class UsuariosDbContext : DbContext
{
    public UsuariosDbContext(DbContextOptions<UsuariosDbContext> options)
        : base(options)
    {
    }

    public DbSet<PerfilUsuario> PerfilesUsuario => Set<PerfilUsuario>();
    public DbSet<HistorialPerfil> HistorialPerfiles => Set<HistorialPerfil>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<PerfilUsuario>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UsuarioId).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.UsuarioId).IsUnique();
            entity.Property(e => e.NombreCompleto).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Correo).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Telefono).HasMaxLength(50);
            entity.Property(e => e.Ciudad).HasMaxLength(100);
            entity.Property(e => e.Direccion).HasMaxLength(250);
        });

        modelBuilder.Entity<HistorialPerfil>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UsuarioId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.CampoModificado).IsRequired().HasMaxLength(100);
            entity.Property(e => e.ValorAnterior).HasMaxLength(500);
            entity.Property(e => e.ValorNuevo).HasMaxLength(500);

            entity.HasIndex(e => e.UsuarioId);
            entity.HasIndex(e => e.FechaCambio);
        });
    }
}
