using System.ComponentModel.DataAnnotations;

namespace Usuarios.Api.DTOs;

public class CrearPerfilInternoDto
{
    [Required(ErrorMessage = "El UsuarioId es obligatorio")]
    public string UsuarioId { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre completo es obligatorio")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "El formato de correo no es válido")]
    public string Correo { get; set; } = string.Empty;

    public string? Telefono { get; set; }
    public string? Ciudad { get; set; }
    public string? Direccion { get; set; }
}

public class ActualizarPerfilDto
{
    [Required(ErrorMessage = "El nombre completo es obligatorio")]
    public string NombreCompleto { get; set; } = string.Empty;

    public string? Telefono { get; set; }
    public string? Ciudad { get; set; }
    public string? Direccion { get; set; }
}

public class PerfilUsuarioDto
{
    public int Id { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string? Telefono { get; set; }
    public string? Ciudad { get; set; }
    public string? Direccion { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaActualizacion { get; set; }
}

public class HistorialPerfilDto
{
    public int Id { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public string CampoModificado { get; set; } = string.Empty;
    public string? ValorAnterior { get; set; }
    public string? ValorNuevo { get; set; }
    public DateTime FechaCambio { get; set; }
}
