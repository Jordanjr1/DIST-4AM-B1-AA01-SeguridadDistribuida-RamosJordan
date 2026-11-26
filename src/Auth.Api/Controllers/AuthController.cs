using System.Security.Claims;
using Auth.Api.Data;
using Auth.Api.Data.Entities;
using Auth.Api.DTOs;
using Auth.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITokenService _tokenService;
    private readonly IGoogleAuthService _googleAuthService;
    private readonly IInternalIntegrationService _integrationService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        ITokenService tokenService,
        IGoogleAuthService googleAuthService,
        IInternalIntegrationService integrationService,
        IConfiguration configuration,
        ILogger<AuthController> logger)
    {
        _userManager = userManager;
        _tokenService = tokenService;
        _googleAuthService = googleAuthService;
        _integrationService = integrationService;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpPost("registro")]
    public async Task<IActionResult> Registrar([FromBody] RegistroRequestDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var usuarioExistente = await _userManager.FindByEmailAsync(dto.Email);
        if (usuarioExistente != null)
        {
            return BadRequest(new { error = "El correo electrónico ya se encuentra registrado." });
        }

        var nuevoUsuario = new ApplicationUser
        {
            UserName = dto.Email,
            Email = dto.Email,
            NombreCompleto = dto.NombreCompleto,
            EstaActivo = true,
            FechaRegistro = DateTime.UtcNow
        };

        var resultadoCreacion = await _userManager.CreateAsync(nuevoUsuario, dto.Password);
        if (!resultadoCreacion.Succeeded)
        {
            var errores = resultadoCreacion.Errors.Select(e => e.Description);
            return BadRequest(new { error = "No fue posible crear el usuario.", detalles = errores });
        }

        await _userManager.AddToRoleAsync(nuevoUsuario, DataSeeder.RolCliente);

        var resultadoPerfil = await _integrationService.CrearPerfilEnUsuariosApiAsync(
            nuevoUsuario.Id,
            nuevoUsuario.NombreCompleto,
            nuevoUsuario.Email,
            dto.Telefono,
            dto.Ciudad,
            dto.Direccion);

        if (!resultadoPerfil.Success)
        {
            _logger.LogError("Fallo al crear perfil en Usuarios.Api para UsuarioId [{UsuarioId}]. Revirtiendo usuario...",
                nuevoUsuario.Id);

            await _userManager.DeleteAsync(nuevoUsuario);

            if (resultadoPerfil.IsTimeout)
            {
                return StatusCode(StatusCodes.Status408RequestTimeout, new
                {
                    statusCode = StatusCodes.Status408RequestTimeout,
                    codigo = "TIMEOUT_COMPENSATED",
                    error = "El servicio de perfiles demoró más de 5 segundos en responder. Se revirtió la creación de la cuenta para mantener la consistencia."
                });
            }

            if (resultadoPerfil.IsServiceUnavailable)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable, new
                {
                    statusCode = StatusCodes.Status503ServiceUnavailable,
                    codigo = "SERVICE_UNAVAILABLE_COMPENSATED",
                    error = "El microservicio de Usuarios no se encuentra disponible. Se revirtió la creación de la cuenta para evitar inconsistencias."
                });
            }

            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                statusCode = StatusCodes.Status500InternalServerError,
                codigo = "PROFILE_CREATION_FAILED",
                error = $"No fue posible crear el perfil de usuario. Detalle: {resultadoPerfil.ErrorMessage}. Registro cancelado y revertido."
            });
        }

        var notifResult = await _integrationService.EnviarBienvenidaAsync(
            nuevoUsuario.Id,
            nuevoUsuario.Email,
            nuevoUsuario.NombreCompleto);

        return StatusCode(StatusCodes.Status201Created, new
        {
            mensaje = "Usuario registrado exitosamente.",
            usuarioId = nuevoUsuario.Id,
            email = nuevoUsuario.Email,
            nombreCompleto = nuevoUsuario.NombreCompleto,
            rol = DataSeeder.RolCliente,
            notificacionBienvenida = notifResult.Success ? "Enviada" : "Fallida/En cola"
        });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var usuario = await _userManager.FindByEmailAsync(dto.Email);
        if (usuario == null)
        {
            return Unauthorized(new { error = "Credenciales inválidas." });
        }

        if (!usuario.EstaActivo)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                statusCode = StatusCodes.Status403Forbidden,
                error = "La cuenta se encuentra inactiva. Por favor comuníquese con el administrador del sistema."
            });
        }

        if (await _userManager.IsLockedOutAsync(usuario))
        {
            var lockoutEnd = await _userManager.GetLockoutEndDateAsync(usuario);
            var minutosRestantes = lockoutEnd.HasValue
                ? Math.Max(1, (int)(lockoutEnd.Value - DateTimeOffset.UtcNow).TotalMinutes)
                : 15;

            _logger.LogWarning("Intento de acceso a cuenta bloqueada: [{Email}]", dto.Email);

            return StatusCode(StatusCodes.Status423Locked, new
            {
                statusCode = StatusCodes.Status423Locked,
                error = $"La cuenta ha sido bloqueada temporalmente debido a múltiples intentos fallidos. Intente nuevamente en {minutosRestantes} minuto(s) o restablezca su contraseña."
            });
        }

        var contrasenaCorrecta = await _userManager.CheckPasswordAsync(usuario, dto.Password);
        if (!contrasenaCorrecta)
        {
            await _userManager.AccessFailedAsync(usuario);

            if (await _userManager.IsLockedOutAsync(usuario))
            {
                _logger.LogWarning("Cuenta bloqueada por superar límite de intentos: [{Email}]", dto.Email);
                return StatusCode(StatusCodes.Status423Locked, new
                {
                    statusCode = StatusCodes.Status423Locked,
                    error = "Cuenta bloqueada temporalmente por superar el límite de 3 intentos fallidos consecutivos. Intente nuevamente en 15 minutos."
                });
            }

            return Unauthorized(new { error = "Credenciales inválidas." });
        }

        await _userManager.ResetAccessFailedCountAsync(usuario);

        var roles = await _userManager.GetRolesAsync(usuario);
        var (token, expiresIn) = _tokenService.GenerarToken(usuario, roles);

        return Ok(new AuthResponseDto
        {
            Token = token,
            TokenType = "Bearer",
            ExpiresInSeconds = expiresIn,
            UsuarioId = usuario.Id,
            Email = usuario.Email ?? string.Empty,
            NombreCompleto = usuario.NombreCompleto,
            Roles = roles
        });
    }

    [HttpPost("google-login")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequestDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var validacion = await _googleAuthService.ValidarIdTokenAsync(dto.IdToken);
        if (!validacion.Succeeded || string.IsNullOrEmpty(validacion.Subject) || string.IsNullOrEmpty(validacion.Email))
        {
            return BadRequest(new
            {
                error = "El ID Token de Google no es válido o no pudo ser verificado.",
                detalle = validacion.ErrorMessage
            });
        }

        var usuario = _userManager.Users.FirstOrDefault(u => u.GoogleSub == validacion.Subject);

        if (usuario == null)
        {
            usuario = await _userManager.FindByEmailAsync(validacion.Email);
            if (usuario != null)
            {
                usuario.GoogleSub = validacion.Subject;
                await _userManager.UpdateAsync(usuario);
            }
        }

        if (usuario != null)
        {
            if (!usuario.EstaActivo)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    statusCode = StatusCodes.Status403Forbidden,
                    error = "La cuenta vinculada a este perfil de Google se encuentra inactiva."
                });
            }

            await _userManager.ResetAccessFailedCountAsync(usuario);
            var roles = await _userManager.GetRolesAsync(usuario);
            var (token, expiresIn) = _tokenService.GenerarToken(usuario, roles);

            return Ok(new AuthResponseDto
            {
                Token = token,
                TokenType = "Bearer",
                ExpiresInSeconds = expiresIn,
                UsuarioId = usuario.Id,
                Email = usuario.Email ?? string.Empty,
                NombreCompleto = usuario.NombreCompleto,
                Roles = roles
            });
        }

        var nuevoUsuario = new ApplicationUser
        {
            UserName = validacion.Email,
            Email = validacion.Email,
            NombreCompleto = validacion.Name ?? validacion.Email,
            GoogleSub = validacion.Subject,
            EstaActivo = true,
            EmailConfirmed = true,
            FechaRegistro = DateTime.UtcNow
        };

        var resultadoCreacion = await _userManager.CreateAsync(nuevoUsuario);
        if (!resultadoCreacion.Succeeded)
        {
            var errores = resultadoCreacion.Errors.Select(e => e.Description);
            return BadRequest(new { error = "No fue posible registrar la cuenta de Google.", detalles = errores });
        }

        await _userManager.AddToRoleAsync(nuevoUsuario, DataSeeder.RolCliente);

        var resultadoPerfil = await _integrationService.CrearPerfilEnUsuariosApiAsync(
            nuevoUsuario.Id,
            nuevoUsuario.NombreCompleto,
            nuevoUsuario.Email,
            null, null, null);

        if (!resultadoPerfil.Success)
        {
            _logger.LogError("Fallo al crear perfil en Usuarios.Api para UsuarioId [{UsuarioId}]. Revertiendo...",
                nuevoUsuario.Id);

            await _userManager.DeleteAsync(nuevoUsuario);

            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                statusCode = StatusCodes.Status500InternalServerError,
                codigo = "GOOGLE_REGISTRATION_COMPENSATED",
                error = "No fue posible completar el alta de perfil para la cuenta de Google. Operación revertida."
            });
        }

        _ = Task.Run(() => _integrationService.EnviarBienvenidaAsync(nuevoUsuario.Id, nuevoUsuario.Email, nuevoUsuario.NombreCompleto));

        var rolesNuevo = new List<string> { DataSeeder.RolCliente };
        var (tokenNuevo, expiresInNuevo) = _tokenService.GenerarToken(nuevoUsuario, rolesNuevo);

        return Ok(new AuthResponseDto
        {
            Token = tokenNuevo,
            TokenType = "Bearer",
            ExpiresInSeconds = expiresInNuevo,
            UsuarioId = nuevoUsuario.Id,
            Email = nuevoUsuario.Email,
            NombreCompleto = nuevoUsuario.NombreCompleto,
            Roles = rolesNuevo
        });
    }

    [HttpPost("olvide-contrasena")]
    public async Task<IActionResult> OlvideContrasena([FromBody] OlvideContrasenaRequestDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var usuario = await _userManager.FindByEmailAsync(dto.Email);

        if (usuario != null && usuario.EstaActivo)
        {
            try
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(usuario);

                var frontendUrl = _configuration["Frontend:ResetPasswordUrl"];
                if (string.IsNullOrWhiteSpace(frontendUrl))
                {
                    frontendUrl = $"{Request.Scheme}://{Request.Host}/Frontend/reset-password.html";
                }

                var enlace = $"{frontendUrl}?email={Uri.EscapeDataString(usuario.Email!)}&token={Uri.EscapeDataString(token)}";

                var notifResult = await _integrationService.EnviarRecuperacionAsync(usuario.Id, usuario.Email!, enlace);
                if (!notifResult.Success)
                {
                    _logger.LogWarning("No se pudo despachar el correo de recuperación para [{Email}]. Detalle: {Detalle}",
                        usuario.Email, notifResult.ErrorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("Excepción al procesar recuperación de contraseña para [{Email}]: {Message}",
                    usuario.Email, ex.Message);
            }
        }

        return Ok(new
        {
            mensaje = "Si el correo electrónico está registrado en nuestro sistema, recibirás en breve un mensaje con las instrucciones para restablecer tu contraseña."
        });
    }

    [HttpPost("restablecer-contrasena")]
    public async Task<IActionResult> RestablecerContrasena([FromBody] RestablecerContrasenaRequestDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var usuario = await _userManager.FindByEmailAsync(dto.Email);
        if (usuario == null)
        {
            return BadRequest(new { error = "El token de restablecimiento es inválido, ha expirado o ya ha sido utilizado." });
        }

        var resultado = await _userManager.ResetPasswordAsync(usuario, dto.Token, dto.NuevaContrasena);
        if (!resultado.Succeeded)
        {
            return BadRequest(new
            {
                error = "El token de restablecimiento es inválido, ha expirado o ya ha sido utilizado.",
                detalles = resultado.Errors.Select(e => e.Description)
            });
        }

        await _userManager.ResetAccessFailedCountAsync(usuario);

        return Ok(new
        {
            mensaje = "Tu contraseña ha sido restablecida exitosamente. Ahora puedes iniciar sesión con tu nueva contraseña."
        });
    }

    [HttpPost("cambiar-contrasena")]
    [Authorize]
    public async Task<IActionResult> CambiarContrasena([FromBody] CambiarContrasenaRequestDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var usuario = await _userManager.FindByIdAsync(userId);
        if (usuario == null)
            return NotFound(new { error = "Usuario no encontrado." });

        var resultado = await _userManager.ChangePasswordAsync(usuario, dto.ContrasenaActual, dto.NuevaContrasena);
        if (!resultado.Succeeded)
        {
            return BadRequest(new
            {
                error = "La contraseña actual es incorrecta o la nueva contraseña no cumple los requisitos de seguridad.",
                detalles = resultado.Errors.Select(e => e.Description)
            });
        }

        return Ok(new { mensaje = "Contraseña modificada exitosamente." });
    }
}
