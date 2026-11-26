using System.Net;
using System.Text;
using System.Text.Json;

namespace Auth.Api.Services;

public class IntegrationResult
{
    public bool Success { get; set; }
    public bool IsTimeout { get; set; }
    public bool IsServiceUnavailable { get; set; }
    public HttpStatusCode? StatusCode { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ResponseBody { get; set; }
}

public interface IInternalIntegrationService
{
    Task<IntegrationResult> CrearPerfilEnUsuariosApiAsync(
        string usuarioId,
        string nombreCompleto,
        string correo,
        string? telefono,
        string? ciudad,
        string? direccion);

    Task<IntegrationResult> EnviarBienvenidaAsync(
        string usuarioId,
        string correo,
        string nombre);

    Task<IntegrationResult> EnviarRecuperacionAsync(
        string usuarioId,
        string correo,
        string enlaceRecuperacion);
}

public class InternalIntegrationService : IInternalIntegrationService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<InternalIntegrationService> _logger;

    public InternalIntegrationService(
        IHttpClientFactory httpClientFactory,
        ILogger<InternalIntegrationService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public async Task<IntegrationResult> CrearPerfilEnUsuariosApiAsync(
        string usuarioId,
        string nombreCompleto,
        string correo,
        string? telefono,
        string? ciudad,
        string? direccion)
    {
        var payload = new
        {
            UsuarioId = usuarioId,
            NombreCompleto = nombreCompleto,
            Correo = correo,
            Telefono = telefono,
            Ciudad = ciudad,
            Direccion = direccion
        };

        return await EjecutarLlamadaHttpAsync("UsuariosClient", "api/usuarios/interno", payload, "Usuarios.Api", usuarioId);
    }

    public async Task<IntegrationResult> EnviarBienvenidaAsync(
        string usuarioId,
        string correo,
        string nombre)
    {
        var payload = new
        {
            UsuarioId = usuarioId,
            Correo = correo,
            Nombre = nombre
        };

        return await EjecutarLlamadaHttpAsync("NotificacionesClient", "api/notificaciones/bienvenida", payload, "Notificaciones.Api", usuarioId);
    }

    public async Task<IntegrationResult> EnviarRecuperacionAsync(
        string usuarioId,
        string correo,
        string enlaceRecuperacion)
    {
        var payload = new
        {
            UsuarioId = usuarioId,
            Correo = correo,
            EnlaceRecuperacion = enlaceRecuperacion
        };

        return await EjecutarLlamadaHttpAsync("NotificacionesClient", "api/notificaciones/recuperacion", payload, "Notificaciones.Api", usuarioId);
    }

    private async Task<IntegrationResult> EjecutarLlamadaHttpAsync(
        string clientName,
        string endpoint,
        object payload,
        string servicioDestino,
        string usuarioId)
    {
        var client = _httpClientFactory.CreateClient(clientName);
        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        try
        {
            var response = await client.PostAsync(endpoint, content);
            var responseBody = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                return new IntegrationResult
                {
                    Success = true,
                    StatusCode = response.StatusCode,
                    ResponseBody = responseBody
                };
            }

            var errorMsg = $"El servicio {servicioDestino} respondió con código {(int)response.StatusCode} ({response.StatusCode}). Detalle: {responseBody}";
            _logger.LogWarning("Fallo en llamada a {Servicio} [{Endpoint}] para usuario {UsuarioId}: {Error}",
                servicioDestino, endpoint, usuarioId, errorMsg);

            return new IntegrationResult
            {
                Success = false,
                StatusCode = response.StatusCode,
                ErrorMessage = errorMsg,
                ResponseBody = responseBody
            };
        }
        catch (OperationCanceledException ex)
        {
            var errorMsg = $"El servicio {servicioDestino} no respondió dentro del tiempo límite de 5 segundos.";
            _logger.LogError("Timeout al conectar con {Servicio} [{Endpoint}] para usuario {UsuarioId}: {Message}",
                servicioDestino, endpoint, usuarioId, ex.Message);

            return new IntegrationResult
            {
                Success = false,
                IsTimeout = true,
                ErrorMessage = errorMsg
            };
        }
        catch (HttpRequestException ex)
        {
            var errorMsg = $"No fue posible establecer conexión con el microservicio {servicioDestino}.";
            _logger.LogError("Servicio no disponible {Servicio} [{Endpoint}] para usuario {UsuarioId}: {Message}",
                servicioDestino, endpoint, usuarioId, ex.Message);

            return new IntegrationResult
            {
                Success = false,
                IsServiceUnavailable = true,
                ErrorMessage = errorMsg
            };
        }
        catch (Exception ex)
        {
            var errorMsg = $"Error inesperado al comunicarse con {servicioDestino}: {ex.Message}";
            _logger.LogError(ex, "Error inesperado en llamada HTTP a {Servicio}", servicioDestino);

            return new IntegrationResult
            {
                Success = false,
                ErrorMessage = errorMsg
            };
        }
    }
}
