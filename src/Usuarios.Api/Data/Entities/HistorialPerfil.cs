using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Usuarios.Api.Data.Entities;

[Table("HistorialPerfiles")]
public class HistorialPerfil
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string UsuarioId { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string CampoModificado { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? ValorAnterior { get; set; }

    [MaxLength(500)]
    public string? ValorNuevo { get; set; }

    public DateTime FechaCambio { get; set; } = DateTime.UtcNow;
}
