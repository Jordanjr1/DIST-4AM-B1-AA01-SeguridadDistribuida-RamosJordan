using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Notificaciones.Api.Data;
using Notificaciones.Api.Data.Entities;

namespace Notificaciones.Api.Services;

public class EmailSenderService : IEmailSenderService
{
    private readonly IConfiguration _configuration;
    private readonly NotificacionesDbContext _dbContext;
    private readonly ILogger<EmailSenderService> _logger;

    public EmailSenderService(
        IConfiguration configuration,
        NotificacionesDbContext dbContext,
        ILogger<EmailSenderService> logger)
    {
        _configuration = configuration;
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<(bool Success, string? ErrorMessage)> EnviarBienvenidaAsync(string usuarioId, string correo, string nombre)
    {
        var asunto = "Bienvenido a la Plataforma";
        var cuerpoHtml = $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e0e0e0; border-radius: 8px;'>
                <h2 style='color: #2b579a;'>¡Hola, {nombre}!</h2>
                <p>Tu cuenta ha sido creada exitosamente.</p>
                <p>Puedes acceder utilizando tu correo: <strong>{correo}</strong>.</p>
                <hr style='border: 0; border-top: 1px solid #eee; margin: 20px 0;' />
                <p style='font-size: 12px; color: #777;'>Mensaje automático del sistema.</p>
            </div>";

        return await ProcesarEnvioAsync(usuarioId, correo, asunto, "Bienvenida", cuerpoHtml);
    }

    public async Task<(bool Success, string? ErrorMessage)> EnviarRecuperacionAsync(string usuarioId, string correo, string enlaceRecuperacion)
    {
        var asunto = "Recuperación de contraseña";
        var cuerpoHtml = $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e0e0e0; border-radius: 8px;'>
                <h2 style='color: #c0392b;'>Recuperación de Contraseña</h2>
                <p>Has solicitado restablecer tu contraseña para la cuenta <strong>{correo}</strong>.</p>
                <p>Haz clic en el siguiente botón para establecer tu nueva contraseña:</p>
                <p style='text-align: center; margin: 30px 0;'>
                    <a href='{enlaceRecuperacion}' style='background-color: #2980b9; color: white; padding: 12px 24px; text-decoration: none; border-radius: 4px; font-weight: bold;'>Restablecer Contraseña</a>
                </p>
                <p style='font-size: 13px; color: #555;'>Si no solicitaste este cambio, puedes ignorar este mensaje.</p>
                <hr style='border: 0; border-top: 1px solid #eee; margin: 20px 0;' />
                <p style='font-size: 12px; color: #777;'>Seguridad Distribuida</p>
            </div>";

        return await ProcesarEnvioAsync(usuarioId, correo, asunto, "RecuperacionContrasena", cuerpoHtml);
    }

    public async Task<(bool Success, string? ErrorMessage)> EnviarAlertaPerfilAsync(string usuarioId, string correo, string detalleCambio)
    {
        var asunto = "Actualización de perfil";
        var cuerpoHtml = $@"
            <div style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px; border: 1px solid #e0e0e0; border-radius: 8px;'>
                <h2 style='color: #27ae60;'>Actualización de Perfil</h2>
                <p>Se han modificado datos en tu perfil de usuario asociado al correo <strong>{correo}</strong>.</p>
                <div style='background-color: #f8f9fa; padding: 15px; border-left: 4px solid #27ae60; margin: 20px 0;'>
                    <p style='margin: 0; font-size: 14px;'><strong>Detalle:</strong> {detalleCambio}</p>
                </div>
                <hr style='border: 0; border-top: 1px solid #eee; margin: 20px 0;' />
                <p style='font-size: 12px; color: #777;'>Seguridad Distribuida</p>
            </div>";

        return await ProcesarEnvioAsync(usuarioId, correo, asunto, "AlertaPerfil", cuerpoHtml);
    }

    private async Task<(bool Success, string? ErrorMessage)> ProcesarEnvioAsync(
        string usuarioId,
        string destinatario,
        string asunto,
        string tipoNotificacion,
        string cuerpoHtml)
    {
        var envioAudit = new EnvioCorreo
        {
            UsuarioId = usuarioId,
            Destinatario = destinatario,
            Asunto = asunto,
            TipoNotificacion = tipoNotificacion,
            FechaEnvio = DateTime.UtcNow
        };

        var host = _configuration["Smtp:Host"];
        var portStr = _configuration["Smtp:Port"];
        var user = _configuration["Smtp:User"];
        var pass = _configuration["Smtp:Password"];
        var from = _configuration["Smtp:From"] ?? "no-reply@seguridaddistribuida.local";
        var enableSsl = bool.TryParse(_configuration["Smtp:EnableSsl"], out var ssl) && ssl;

        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
        {
            var aviso = "Servidor SMTP no configurado.";
            _logger.LogWarning("Notificación [{Tipo}] para Usuario [{UsuarioId}] hacia [{Destinatario}]: {Aviso}",
                tipoNotificacion, usuarioId, destinatario, aviso);

            envioAudit.Estado = "Fallido";
            envioAudit.DetalleError = aviso;

            _dbContext.EnviosCorreo.Add(envioAudit);
            await _dbContext.SaveChangesAsync();

            return (false, aviso);
        }

        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Seguridad Distribuida", from));
            message.To.Add(new MailboxAddress(destinatario, destinatario));
            message.Subject = asunto;

            var bodyBuilder = new BodyBuilder { HtmlBody = cuerpoHtml };
            message.Body = bodyBuilder.ToMessageBody();

            int port = int.TryParse(portStr, out var p) ? p : 587;

            using var client = new SmtpClient();
            var secureSocketOptions = enableSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto;
            await client.ConnectAsync(host, port, secureSocketOptions);
            await client.AuthenticateAsync(user, pass);
            await client.SendAsync(message);
            await client.DisconnectAsync(true);

            envioAudit.Estado = "Enviado";
            envioAudit.DetalleError = null;

            _dbContext.EnviosCorreo.Add(envioAudit);
            await _dbContext.SaveChangesAsync();

            return (true, null);
        }
        catch (Exception ex)
        {
            var error = $"Error al enviar correo: {ex.Message}";
            _logger.LogError(ex, "Error al enviar notificación [{Tipo}] a [{Destinatario}]", tipoNotificacion, destinatario);

            envioAudit.Estado = "Fallido";
            envioAudit.DetalleError = error.Length > 1000 ? error[..1000] : error;

            _dbContext.EnviosCorreo.Add(envioAudit);
            await _dbContext.SaveChangesAsync();

            return (false, error);
        }
    }
}
