using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Notificaciones.Api.Data.Entities;

[Table("EnviosCorreo")]
public class EnvioCorreo
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string UsuarioId { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    [EmailAddress]
    public string Destinatario { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Asunto { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string TipoNotificacion { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Estado { get; set; } = "Enviado"; // "Enviado" | "Fallido"

    [MaxLength(1000)]
    public string? DetalleError { get; set; }

    public DateTime FechaEnvio { get; set; } = DateTime.UtcNow;
}
