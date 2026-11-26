using Microsoft.AspNetCore.Identity;

namespace Auth.Api.Data.Entities;

public class ApplicationUser : IdentityUser
{
    public string NombreCompleto { get; set; } = string.Empty;
    public bool EstaActivo { get; set; } = true;
    public string? GoogleSub { get; set; }
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
}
