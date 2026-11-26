using System.ComponentModel.DataAnnotations;

namespace Notificaciones.Api.DTOs;

public class RecuperacionRequest
{
    [Required(ErrorMessage = "El UsuarioId es obligatorio")]
    public string UsuarioId { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "El formato de correo no es válido")]
    public string Correo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El enlace de recuperación es obligatorio")]
    public string EnlaceRecuperacion { get; set; } = string.Empty;
}
