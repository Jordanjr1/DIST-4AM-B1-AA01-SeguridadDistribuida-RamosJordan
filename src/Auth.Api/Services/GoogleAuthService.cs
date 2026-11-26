using Google.Apis.Auth;

namespace Auth.Api.Services;

public class GoogleValidationResult
{
    public bool Succeeded { get; set; }
    public string? ErrorMessage { get; set; }
    public string? Subject { get; set; }
    public string? Email { get; set; }
    public string? Name { get; set; }
    public bool EmailVerified { get; set; }
}

public interface IGoogleAuthService
{
    Task<GoogleValidationResult> ValidarIdTokenAsync(string idToken);
}

public class GoogleAuthService : IGoogleAuthService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<GoogleAuthService> _logger;

    public GoogleAuthService(IConfiguration configuration, ILogger<GoogleAuthService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<GoogleValidationResult> ValidarIdTokenAsync(string idToken)
    {
        if (string.IsNullOrWhiteSpace(idToken))
        {
            return new GoogleValidationResult
            {
                Succeeded = false,
                ErrorMessage = "El ID Token de Google no puede estar vacío."
            };
        }

        var clientId = _configuration["Google:ClientId"];

        try
        {
            var settings = new GoogleJsonWebSignature.ValidationSettings();
            if (!string.IsNullOrWhiteSpace(clientId))
            {
                settings.Audience = new[] { clientId };
            }

            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);

            if (payload == null)
            {
                return new GoogleValidationResult
                {
                    Succeeded = false,
                    ErrorMessage = "La validación del token no devolvió datos válidos."
                };
            }

            if (!payload.EmailVerified)
            {
                return new GoogleValidationResult
                {
                    Succeeded = false,
                    ErrorMessage = "El correo de la cuenta no está verificado."
                };
            }

            return new GoogleValidationResult
            {
                Succeeded = true,
                Subject = payload.Subject,
                Email = payload.Email,
                Name = payload.Name,
                EmailVerified = payload.EmailVerified
            };
        }
        catch (InvalidJwtException ex)
        {
            _logger.LogWarning("Token inválido: {Message}", ex.Message);
            return new GoogleValidationResult
            {
                Succeeded = false,
                ErrorMessage = $"El token es inválido o ha expirado: {ex.Message}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al validar ID Token");
            return new GoogleValidationResult
            {
                Succeeded = false,
                ErrorMessage = $"Error al procesar autenticación: {ex.Message}"
            };
        }
    }
}
