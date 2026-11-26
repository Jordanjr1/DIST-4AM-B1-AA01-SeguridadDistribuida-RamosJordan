using System.ComponentModel.DataAnnotations;

namespace Notificaciones.Api.DTOs;

public class BienvenidaRequest
{
    [Required(ErrorMessage = "El UsuarioId es obligatorio")]
    public string UsuarioId { get; set; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio")]
    [EmailAddress(ErrorMessage = "El formato de correo no es válido")]
    public string Correo { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre es obligatorio")]
    public string Nombre { get; set; } = string.Empty;
}
