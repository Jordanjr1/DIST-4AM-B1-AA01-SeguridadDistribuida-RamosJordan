using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Usuarios.Api.Data;
using Usuarios.Api.Data.Entities;
using Usuarios.Api.DTOs;
using Usuarios.Api.Filters;
using Usuarios.Api.Services;

namespace Usuarios.Api.Controllers;

[ApiController]
[Route("api/usuarios")]
public class UsuariosController : ControllerBase
{
    private readonly UsuariosDbContext _dbContext;
    private readonly INotificacionesClientService _notificacionesService;
    private readonly ILogger<UsuariosController> _logger;

    public UsuariosController(
        UsuariosDbContext dbContext,
        INotificacionesClientService notificacionesService,
        ILogger<UsuariosController> logger)
    {
        _dbContext = dbContext;
        _notificacionesService = notificacionesService;
        _logger = logger;
    }

    [HttpPost("interno")]
    [ApiKeyAuth]
    public async Task<IActionResult> CrearPerfilInterno([FromBody] CrearPerfilInternoDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var existe = await _dbContext.PerfilesUsuario
            .AnyAsync(p => p.UsuarioId == dto.UsuarioId);

        if (existe)
        {
            return Conflict(new
            {
                error = $"Ya existe un perfil para el UsuarioId '{dto.UsuarioId}'."
            });
        }

        var nuevoPerfil = new PerfilUsuario
        {
            UsuarioId = dto.UsuarioId,
            NombreCompleto = dto.NombreCompleto,
            Correo = dto.Correo,
            Telefono = dto.Telefono,
            Ciudad = dto.Ciudad,
            Direccion = dto.Direccion,
            FechaCreacion = DateTime.UtcNow
        };

        _dbContext.PerfilesUsuario.Add(nuevoPerfil);
        await _dbContext.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, new PerfilUsuarioDto
        {
            Id = nuevoPerfil.Id,
            UsuarioId = nuevoPerfil.UsuarioId,
            NombreCompleto = nuevoPerfil.NombreCompleto,
            Correo = nuevoPerfil.Correo,
            Telefono = nuevoPerfil.Telefono,
            Ciudad = nuevoPerfil.Ciudad,
            Direccion = nuevoPerfil.Direccion,
            FechaCreacion = nuevoPerfil.FechaCreacion,
            FechaActualizacion = nuevoPerfil.FechaActualizacion
        });
    }

    [HttpGet("mi-perfil")]
    [Authorize]
    public async Task<IActionResult> ObtenerMiPerfil()
    {
        var currentUserId = ObtenerUsuarioIdActual();
        if (string.IsNullOrEmpty(currentUserId))
        {
            return Unauthorized(new { error = "No se encontró el identificador de usuario en los claims del token." });
        }

        var perfil = await _dbContext.PerfilesUsuario
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UsuarioId == currentUserId);

        if (perfil == null)
        {
            return NotFound(new { error = "Perfil de usuario no encontrado en la base de datos." });
        }

        return Ok(MapearADto(perfil));
    }

    [HttpGet("{usuarioId}")]
    [Authorize]
    public async Task<IActionResult> ObtenerPerfilPorId(string usuarioId)
    {
        var currentUserId = ObtenerUsuarioIdActual();
        var esAdmin = User.IsInRole("Administrador");

        if (!esAdmin && !string.Equals(currentUserId, usuarioId, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Acceso denegado (403): Usuario {Current} intentó consultar perfil de {Target}",
                currentUserId, usuarioId);

            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                statusCode = StatusCodes.Status403Forbidden,
                error = "Acceso denegado: No tienes autorización para consultar el perfil de otro usuario. Se requiere rol de Administrador."
            });
        }

        var perfil = await _dbContext.PerfilesUsuario
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);

        if (perfil == null)
        {
            return NotFound(new { error = $"Perfil con UsuarioId '{usuarioId}' no encontrado." });
        }

        return Ok(MapearADto(perfil));
    }

    [HttpPut("{usuarioId}")]
    [Authorize]
    public async Task<IActionResult> ActualizarPerfil(string usuarioId, [FromBody] ActualizarPerfilDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var currentUserId = ObtenerUsuarioIdActual();
        var esAdmin = User.IsInRole("Administrador");

        if (!esAdmin && !string.Equals(currentUserId, usuarioId, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Modificación denegada (403): Usuario {Current} intentó modificar perfil de {Target}",
                currentUserId, usuarioId);

            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                statusCode = StatusCodes.Status403Forbidden,
                error = "Acceso denegado: No tienes autorización para modificar el perfil de otro usuario."
            });
        }

        var perfil = await _dbContext.PerfilesUsuario
            .FirstOrDefaultAsync(p => p.UsuarioId == usuarioId);

        if (perfil == null)
        {
            return NotFound(new { error = $"Perfil con UsuarioId '{usuarioId}' no encontrado." });
        }

        var ahora = DateTime.UtcNow;
        var cambiosRegistrados = new List<string>();

        if (!string.Equals(perfil.NombreCompleto, dto.NombreCompleto, StringComparison.Ordinal))
        {
            _dbContext.HistorialPerfiles.Add(new HistorialPerfil
            {
                UsuarioId = usuarioId,
                CampoModificado = nameof(PerfilUsuario.NombreCompleto),
                ValorAnterior = perfil.NombreCompleto,
                ValorNuevo = dto.NombreCompleto,
                FechaCambio = ahora
            });
            cambiosRegistrados.Add($"NombreCompleto: '{perfil.NombreCompleto}' -> '{dto.NombreCompleto}'");
            perfil.NombreCompleto = dto.NombreCompleto;
        }

        if (!string.Equals(perfil.Telefono, dto.Telefono, StringComparison.Ordinal))
        {
            _dbContext.HistorialPerfiles.Add(new HistorialPerfil
            {
                UsuarioId = usuarioId,
                CampoModificado = nameof(PerfilUsuario.Telefono),
                ValorAnterior = perfil.Telefono,
                ValorNuevo = dto.Telefono,
                FechaCambio = ahora
            });
            cambiosRegistrados.Add($"Telefono: '{perfil.Telefono}' -> '{dto.Telefono}'");
            perfil.Telefono = dto.Telefono;
        }

        if (!string.Equals(perfil.Ciudad, dto.Ciudad, StringComparison.Ordinal))
        {
            _dbContext.HistorialPerfiles.Add(new HistorialPerfil
            {
                UsuarioId = usuarioId,
                CampoModificado = nameof(PerfilUsuario.Ciudad),
                ValorAnterior = perfil.Ciudad,
                ValorNuevo = dto.Ciudad,
                FechaCambio = ahora
            });
            cambiosRegistrados.Add($"Ciudad: '{perfil.Ciudad}' -> '{dto.Ciudad}'");
            perfil.Ciudad = dto.Ciudad;
        }

        if (!string.Equals(perfil.Direccion, dto.Direccion, StringComparison.Ordinal))
        {
            _dbContext.HistorialPerfiles.Add(new HistorialPerfil
            {
                UsuarioId = usuarioId,
                CampoModificado = nameof(PerfilUsuario.Direccion),
                ValorAnterior = perfil.Direccion,
                ValorNuevo = dto.Direccion,
                FechaCambio = ahora
            });
            cambiosRegistrados.Add($"Direccion: '{perfil.Direccion}' -> '{dto.Direccion}'");
            perfil.Direccion = dto.Direccion;
        }

        if (cambiosRegistrados.Any())
        {
            perfil.FechaActualizacion = ahora;
            await _dbContext.SaveChangesAsync();

            var detalleTexto = string.Join("; ", cambiosRegistrados);
            _ = Task.Run(async () =>
            {
                await _notificacionesService.NotificarAlertaPerfilAsync(perfil.UsuarioId, perfil.Correo, detalleTexto);
            });
        }

        return Ok(new
        {
            mensaje = "Perfil actualizado correctamente.",
            cambios = cambiosRegistrados,
            perfil = MapearADto(perfil)
        });
    }

    [HttpGet("{usuarioId}/historial")]
    [Authorize]
    public async Task<IActionResult> ObtenerHistorialPerfil(string usuarioId)
    {
        var currentUserId = ObtenerUsuarioIdActual();
        var esAdmin = User.IsInRole("Administrador");

        if (!esAdmin && !string.Equals(currentUserId, usuarioId, StringComparison.OrdinalIgnoreCase))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                statusCode = StatusCodes.Status403Forbidden,
                error = "Acceso denegado: No tienes autorización para consultar el historial de este usuario."
            });
        }

        var historial = await _dbContext.HistorialPerfiles
            .AsNoTracking()
            .Where(h => h.UsuarioId == usuarioId)
            .OrderByDescending(h => h.FechaCambio)
            .Select(h => new HistorialPerfilDto
            {
                Id = h.Id,
                UsuarioId = h.UsuarioId,
                CampoModificado = h.CampoModificado,
                ValorAnterior = h.ValorAnterior,
                ValorNuevo = h.ValorNuevo,
                FechaCambio = h.FechaCambio
            })
            .ToListAsync();

        return Ok(historial);
    }

    private string? ObtenerUsuarioIdActual()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub");
    }

    private static PerfilUsuarioDto MapearADto(PerfilUsuario p) => new()
    {
        Id = p.Id,
        UsuarioId = p.UsuarioId,
        NombreCompleto = p.NombreCompleto,
        Correo = p.Correo,
        Telefono = p.Telefono,
        Ciudad = p.Ciudad,
        Direccion = p.Direccion,
        FechaCreacion = p.FechaCreacion,
        FechaActualizacion = p.FechaActualizacion
    };
}
