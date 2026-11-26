namespace Notificaciones.Api.Services;

public interface IEmailSenderService
{
    Task<(bool Success, string? ErrorMessage)> EnviarBienvenidaAsync(string usuarioId, string correo, string nombre);
    Task<(bool Success, string? ErrorMessage)> EnviarRecuperacionAsync(string usuarioId, string correo, string enlaceRecuperacion);
    Task<(bool Success, string? ErrorMessage)> EnviarAlertaPerfilAsync(string usuarioId, string correo, string detalleCambio);
}
