using Auth.Api.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Auth.Api.Data;

public class AuthDbContext : IdentityDbContext<ApplicationUser, IdentityRole, string>
{
    public AuthDbContext(DbContextOptions<AuthDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Configuración específica de ApplicationUser
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.NombreCompleto)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(u => u.GoogleSub)
                .HasMaxLength(150);

            entity.HasIndex(u => u.GoogleSub)
                .IsUnique()
                .HasFilter("[GoogleSub] IS NOT NULL");
        });
    }
}
