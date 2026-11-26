using Auth.Api.Data;
using Auth.Api.Data.Entities;
using Auth.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Auth.Api.Controllers;

[ApiController]
[Route("api/auth/admin")]
[Authorize(Roles = "Administrador")]
public class AdminController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        UserManager<ApplicationUser> userManager,
        ILogger<AdminController> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    [HttpGet("usuarios")]
    public async Task<IActionResult> ListarUsuarios()
    {
        var usuarios = await _userManager.Users.ToListAsync();
        var lista = new List<UsuarioAdminDto>();

        foreach (var u in usuarios)
        {
            var roles = await _userManager.GetRolesAsync(u);
            lista.Add(new UsuarioAdminDto
            {
                Id = u.Id,
                Email = u.Email ?? string.Empty,
                NombreCompleto = u.NombreCompleto,
                EstaActivo = u.EstaActivo,
                GoogleSub = u.GoogleSub,
                FechaRegistro = u.FechaRegistro,
                Roles = roles
            });
        }

        return Ok(lista);
    }

    [HttpPut("usuarios/{id}/rol")]
    public async Task<IActionResult> CambiarRol(string id, [FromBody] CambiarRolRequestDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario == null)
            return NotFound(new { error = $"Usuario con ID '{id}' no encontrado." });

        var rolesActuales = await _userManager.GetRolesAsync(usuario);
        var esAdminActual = rolesActuales.Contains(DataSeeder.RolAdministrador);

        if (esAdminActual && !string.Equals(dto.Rol, DataSeeder.RolAdministrador, StringComparison.OrdinalIgnoreCase))
        {
            var administradoresActivos = await ObtenerConteoAdministradoresActivosAsync();

            if (administradoresActivos <= 1 && usuario.EstaActivo)
            {
                _logger.LogWarning("Intento denegado de revocar rol al último administrador activo [{Email}]", usuario.Email);
                return BadRequest(new
                {
                    error = "Operación denegada: No es posible quitar el rol de Administrador al único administrador activo del sistema."
                });
            }
        }

        await _userManager.RemoveFromRolesAsync(usuario, rolesActuales);
        await _userManager.AddToRoleAsync(usuario, dto.Rol);

        return Ok(new
        {
            mensaje = $"Rol del usuario '{usuario.Email}' actualizado correctamente a '{dto.Rol}'.",
            usuarioId = usuario.Id,
            nuevoRol = dto.Rol
        });
    }

    [HttpPut("usuarios/{id}/estado")]
    public async Task<IActionResult> CambiarEstado(string id, [FromBody] CambiarEstadoRequestDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var usuario = await _userManager.FindByIdAsync(id);
        if (usuario == null)
            return NotFound(new { error = $"Usuario con ID '{id}' no encontrado." });

        if (!dto.EstaActivo && usuario.EstaActivo)
        {
            var esAdmin = await _userManager.IsInRoleAsync(usuario, DataSeeder.RolAdministrador);
            if (esAdmin)
            {
                var administradoresActivos = await ObtenerConteoAdministradoresActivosAsync();
                if (administradoresActivos <= 1)
                {
                    _logger.LogWarning("Intento denegado de deshabilitar al último administrador activo [{Email}]", usuario.Email);
                    return BadRequest(new
                    {
                        error = "Operación denegada: No es posible deshabilitar al único administrador activo del sistema."
                    });
                }
            }
        }

        usuario.EstaActivo = dto.EstaActivo;
        await _userManager.UpdateAsync(usuario);

        return Ok(new
        {
            mensaje = $"Estado del usuario '{usuario.Email}' actualizado correctamente a {(dto.EstaActivo ? "Activo" : "Inactivo")}.",
            usuarioId = usuario.Id,
            estaActivo = dto.EstaActivo
        });
    }

    private async Task<int> ObtenerConteoAdministradoresActivosAsync()
    {
        var usuariosEnRolAdmin = await _userManager.GetUsersInRoleAsync(DataSeeder.RolAdministrador);
        return usuariosEnRolAdmin.Count(u => u.EstaActivo);
    }
}
