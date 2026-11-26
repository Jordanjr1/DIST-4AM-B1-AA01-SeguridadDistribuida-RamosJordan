using Auth.Api.Data.Entities;
using Microsoft.AspNetCore.Identity;

namespace Auth.Api.Data;

public static class DataSeeder
{
    public const string RolCliente = "Cliente";
    public const string RolAdministrador = "Administrador";

    public static async Task SeedAsync(IServiceProvider serviceProvider, IConfiguration configuration, ILogger logger)
    {
        using var scope = serviceProvider.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        string[] roles = [RolCliente, RolAdministrador];
        foreach (var rol in roles)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        var adminEmail = configuration["AdminSeed:Email"];
        var adminPassword = configuration["AdminSeed:Password"];
        var adminNombre = configuration["AdminSeed:NombreCompleto"] ?? "Administrador del Sistema";

        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            var adminExistente = await userManager.FindByEmailAsync(adminEmail);
            if (adminExistente == null)
            {
                var nuevoAdmin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    NombreCompleto = adminNombre,
                    EstaActivo = true,
                    EmailConfirmed = true,
                    FechaRegistro = DateTime.UtcNow
                };

                var createResult = await userManager.CreateAsync(nuevoAdmin, adminPassword);
                if (createResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(nuevoAdmin, RolAdministrador);
                }
                else
                {
                    var errores = string.Join(", ", createResult.Errors.Select(e => e.Description));
                    logger.LogError("Error al inicializar admin: {Errores}", errores);
                }
            }
            else
            {
                if (!await userManager.IsInRoleAsync(adminExistente, RolAdministrador))
                {
                    await userManager.AddToRoleAsync(adminExistente, RolAdministrador);
                }
            }
        }
    }
}
