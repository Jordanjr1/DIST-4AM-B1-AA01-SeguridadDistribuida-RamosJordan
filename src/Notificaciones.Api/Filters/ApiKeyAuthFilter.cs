using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Notificaciones.Api.Filters;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class ApiKeyAuthAttribute : TypeFilterAttribute
{
    public ApiKeyAuthAttribute() : base(typeof(ApiKeyAuthFilter))
    {
    }
}

public class ApiKeyAuthFilter : IAsyncActionFilter
{
    private const string HeaderApiKeyName = "X-Internal-Api-Key";
    private readonly IConfiguration _configuration;
    private readonly ILogger<ApiKeyAuthFilter> _logger;

    public ApiKeyAuthFilter(IConfiguration configuration, ILogger<ApiKeyAuthFilter> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (!context.HttpContext.Request.Headers.TryGetValue(HeaderApiKeyName, out var extractedApiKey))
        {
            _logger.LogWarning("Intento de acceso rechazado: Header {Header} ausente desde IP {IP}",
                HeaderApiKeyName, context.HttpContext.Connection.RemoteIpAddress);

            context.Result = new ObjectResult(new
            {
                statusCode = StatusCodes.Status401Unauthorized,
                error = "Acceso no autorizado: Se requiere la cabecera 'X-Internal-Api-Key' válida para consumir este microservicio."
            })
            {
                StatusCode = StatusCodes.Status401Unauthorized
            };
            return;
        }

        var configuredApiKey = _configuration["InternalSecurity:ApiKey"];

        if (string.IsNullOrWhiteSpace(configuredApiKey) || !string.Equals(configuredApiKey, extractedApiKey, StringComparison.Ordinal))
        {
            _logger.LogWarning("Intento de acceso rechazado: API Key interna inválida desde IP {IP}",
                context.HttpContext.Connection.RemoteIpAddress);

            context.Result = new ObjectResult(new
            {
                statusCode = StatusCodes.Status401Unauthorized,
                error = "Acceso no autorizado: La 'X-Internal-Api-Key' proporcionada no es válida."
            })
            {
                StatusCode = StatusCodes.Status401Unauthorized
            };
            return;
        }

        await next();
    }
}
