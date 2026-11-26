using Microsoft.EntityFrameworkCore;
using Notificaciones.Api.Data.Entities;

namespace Notificaciones.Api.Data;

public class NotificacionesDbContext : DbContext
{
    public NotificacionesDbContext(DbContextOptions<NotificacionesDbContext> options)
        : base(options)
    {
    }

    public DbSet<EnvioCorreo> EnviosCorreo => Set<EnvioCorreo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<EnvioCorreo>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UsuarioId).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Destinatario).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Asunto).IsRequired().HasMaxLength(200);
            entity.Property(e => e.TipoNotificacion).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Estado).IsRequired().HasMaxLength(20);
            entity.Property(e => e.DetalleError).HasMaxLength(1000);

            entity.HasIndex(e => e.UsuarioId);
            entity.HasIndex(e => e.FechaEnvio);
        });
    }
}
