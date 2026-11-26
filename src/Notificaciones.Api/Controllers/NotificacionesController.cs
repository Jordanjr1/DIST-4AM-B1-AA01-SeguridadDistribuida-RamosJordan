using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Notificaciones.Api.Data;
using Notificaciones.Api.DTOs;
using Notificaciones.Api.Filters;
using Notificaciones.Api.Services;

namespace Notificaciones.Api.Controllers;

[ApiController]
[Route("api/notificaciones")]
[ApiKeyAuth]
public class NotificacionesController : ControllerBase
{
    private readonly IEmailSenderService _emailSender;
    private readonly NotificacionesDbContext _dbContext;
    private readonly ILogger<NotificacionesController> _logger;

    public NotificacionesController(
        IEmailSenderService emailSender,
        NotificacionesDbContext dbContext,
        ILogger<NotificacionesController> logger)
    {
        _emailSender = emailSender;
        _dbContext = dbContext;
        _logger = logger;
    }

    [HttpPost("bienvenida")]
    public async Task<IActionResult> EnviarBienvenida([FromBody] BienvenidaRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var (success, error) = await _emailSender.EnviarBienvenidaAsync(request.UsuarioId, request.Correo, request.Nombre);

        return Ok(new
        {
            mensaje = "Solicitud de correo de bienvenida procesada",
            usuarioId = request.UsuarioId,
            correo = request.Correo,
            estado = success ? "Enviado" : "Fallido",
            detalle = error
        });
    }

    [HttpPost("recuperacion")]
    public async Task<IActionResult> EnviarRecuperacion([FromBody] RecuperacionRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var (success, error) = await _emailSender.EnviarRecuperacionAsync(request.UsuarioId, request.Correo, request.EnlaceRecuperacion);

        return Ok(new
        {
            mensaje = "Solicitud de correo de recuperación procesada",
            usuarioId = request.UsuarioId,
            correo = request.Correo,
            estado = success ? "Enviado" : "Fallido",
            detalle = error
        });
    }

    [HttpPost("alerta-perfil")]
    public async Task<IActionResult> EnviarAlertaPerfil([FromBody] AlertaPerfilRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var (success, error) = await _emailSender.EnviarAlertaPerfilAsync(request.UsuarioId, request.Correo, request.DetalleCambio);

        return Ok(new
        {
            mensaje = "Alerta de cambio de perfil procesada",
            usuarioId = request.UsuarioId,
            correo = request.Correo,
            estado = success ? "Enviado" : "Fallido",
            detalle = error
        });
    }

    [HttpGet("historial/{usuarioId}")]
    public async Task<IActionResult> ObtenerHistorial(string usuarioId)
    {
        var historial = await _dbContext.EnviosCorreo
            .Where(e => e.UsuarioId == usuarioId)
            .OrderByDescending(e => e.FechaEnvio)
            .Select(e => new
            {
                e.Id,
                e.UsuarioId,
                e.Destinatario,
                e.Asunto,
                e.TipoNotificacion,
                e.Estado,
                e.DetalleError,
                e.FechaEnvio
            })
            .ToListAsync();

        return Ok(historial);
    }
}
