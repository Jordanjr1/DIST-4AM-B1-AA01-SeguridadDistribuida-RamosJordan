using System.Text;
using System.Text.Json;

namespace Usuarios.Api.Services;

public interface INotificacionesClientService
{
    Task NotificarAlertaPerfilAsync(string usuarioId, string correo, string detalleCambio);
}

public class NotificacionesClientService : INotificacionesClientService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<NotificacionesClientService> _logger;

    public NotificacionesClientService(
        IHttpClientFactory httpClientFactory,
        ILogger<NotificacionesClientService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task NotificarAlertaPerfilAsync(string usuarioId, string correo, string detalleCambio)
    {
        try
        {
            var client = _httpClientFactory.CreateClient("NotificacionesClient");
            var payload = new
            {
                UsuarioId = usuarioId,
                Correo = correo,
                DetalleCambio = detalleCambio
            };

            var content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            var response = await client.PostAsync("api/notificaciones/alerta-perfil", content);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Alerta de perfil enviada a Notificaciones.Api para el usuario {UsuarioId}", usuarioId);
            }
            else
            {
                _logger.LogWarning("Notificaciones.Api respondió con código {Status} al intentar alertar perfil de {UsuarioId}",
                    response.StatusCode, usuarioId);
            }
        }
        catch (OperationCanceledException ex)
        {
            _logger.LogWarning("Timeout al contactar Notificaciones.Api desde Usuarios.Api: {Message}", ex.Message);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning("Error de conectividad con Notificaciones.Api desde Usuarios.Api: {Message}", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inesperado al alertar cambio de perfil para el usuario {UsuarioId}", usuarioId);
        }
    }
}
