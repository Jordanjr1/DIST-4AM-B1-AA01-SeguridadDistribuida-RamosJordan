using System.ComponentModel.DataAnnotations;

namespace Auth.Api.DTOs;

public class RegistroRequestDto
{
    [Required(ErrorMessage = "El nombre completo es obligatorio")]
    [StringLength(200, MinimumLength = 3, ErrorMessage = "El nombre completo debe tener entre 3 y 200 caracteres")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo electrónico es obligatorio")]
    [EmailAddress(ErrorMessage = "El formato de correo no es válido")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña debe tener al menos 8 caracteres")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "La confirmación de contraseña es obligatoria")]
    [Compare("Password", ErrorMessage = "Las contraseñas no coinciden")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string? Telefono { get; set; }
    public string? Ciudad { get; set; }
    public string? Direccion { get; set; }
}

public class LoginRequestDto
{
    [Required(ErrorMessage = "El correo electrónico es obligatorio")]
    [EmailAddress(ErrorMessage = "El formato de correo no es válido")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria")]
    public string Password { get; set; } = string.Empty;
}

public class GoogleLoginRequestDto
{
    [Required(ErrorMessage = "El ID Token de Google (credential) es obligatorio")]
    public string IdToken { get; set; } = string.Empty;
}

public class OlvideContrasenaRequestDto
{
    [Required(ErrorMessage = "El correo electrónico es obligatorio")]
    [EmailAddress(ErrorMessage = "El formato de correo no es válido")]
    public string Email { get; set; } = string.Empty;
}

public class RestablecerContrasenaRequestDto
{
    [Required(ErrorMessage = "El correo electrónico es obligatorio")]
    [EmailAddress(ErrorMessage = "El formato de correo no es válido")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El token de recuperación es obligatorio")]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "La nueva contraseña es obligatoria")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La nueva contraseña debe tener al menos 8 caracteres")]
    public string NuevaContrasena { get; set; } = string.Empty;

    [Required(ErrorMessage = "La confirmación de la nueva contraseña es obligatoria")]
    [Compare("NuevaContrasena", ErrorMessage = "Las contraseñas no coinciden")]
    public string ConfirmarContrasena { get; set; } = string.Empty;
}

public class CambiarContrasenaRequestDto
{
    [Required(ErrorMessage = "La contraseña actual es obligatoria")]
    public string ContrasenaActual { get; set; } = string.Empty;

    [Required(ErrorMessage = "La nueva contraseña es obligatoria")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La nueva contraseña debe tener al menos 8 caracteres")]
    public string NuevaContrasena { get; set; } = string.Empty;

    [Required(ErrorMessage = "La confirmación de la nueva contraseña es obligatoria")]
    [Compare("NuevaContrasena", ErrorMessage = "Las contraseñas no coinciden")]
    public string ConfirmarContrasena { get; set; } = string.Empty;
}

public class CambiarRolRequestDto
{
    [Required(ErrorMessage = "El nuevo rol es obligatorio")]
    [RegularExpression("^(Cliente|Administrador)$", ErrorMessage = "El rol debe ser 'Cliente' o 'Administrador'")]
    public string Rol { get; set; } = string.Empty;
}

public class CambiarEstadoRequestDto
{
    [Required(ErrorMessage = "El estado 'estaActivo' es obligatorio")]
    public bool EstaActivo { get; set; }
}

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public int ExpiresInSeconds { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public IList<string> Roles { get; set; } = new List<string>();
}

public class UsuarioAdminDto
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public bool EstaActivo { get; set; }
    public string? GoogleSub { get; set; }
    public DateTime FechaRegistro { get; set; }
    public IList<string> Roles { get; set; } = new List<string>();
}
