namespace Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.DTOs.Auth;
using Application.Interfaces;
using BCrypt.Net;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserRepository _userRepo;

    public UsersController(IUserRepository userRepo)
    {
        _userRepo = userRepo;
    }

    private int GetOrganizationId() =>
        int.Parse(User.FindFirst("OrganizationId")!.Value);

    private int GetUserId() =>
        int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    private bool IsAdmin() => User.IsInRole("Administrador");

    private static UserDto ToDto(Domain.Entities.User u) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email,
        Role = u.Role?.Name ?? string.Empty,
        OrganizationId = u.OrganizationId,
        IsActive = u.IsActive,
        CreatedAt = u.CreatedAt
    };

    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        var user = await _userRepo.GetByIdAsync(GetUserId());
        if (user == null) return NotFound();
        return Ok(ToDto(user));
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateProfileDto dto)
    {
        var userId = GetUserId();
        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null) return NotFound();

        if (!string.Equals(user.Email, dto.Email, StringComparison.OrdinalIgnoreCase))
        {
            var existing = await _userRepo.GetByEmailAsync(dto.Email);
            if (existing != null && existing.Id != userId)
                return Conflict(new { message = "El email ya está en uso." });
        }

        user.FullName = dto.FullName;
        user.Email = dto.Email;
        await _userRepo.UpdateAsync(user);
        return Ok(new { message = "Perfil actualizado." });
    }

    [HttpPut("me/password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var user = await _userRepo.GetByIdAsync(GetUserId());
        if (user == null) return NotFound();

        if (!BCrypt.Verify(dto.CurrentPassword, user.PasswordHash))
            return BadRequest(new { message = "La contraseña actual es incorrecta." });

        if (dto.NewPassword.Length < 6)
            return BadRequest(new { message = "La nueva contraseña debe tener al menos 6 caracteres." });

        await _userRepo.UpdatePasswordAsync(user.Id, BCrypt.HashPassword(dto.NewPassword));
        return Ok(new { message = "Contraseña actualizada." });
    }

    [HttpGet]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 20;

        var result = await _userRepo.GetAllByOrganizationAsync(GetOrganizationId(), page, pageSize);
        return Ok(new
        {
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.TotalPages,
            Items = result.Items.Select(ToDto)
        });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        if (!IsAdmin() && id != GetUserId())
            return Forbid();

        var user = await _userRepo.GetByIdAsync(id);
        if (user == null || user.OrganizationId != GetOrganizationId())
            return NotFound(new { message = "Usuario no encontrado." });

        return Ok(ToDto(user));
    }

    [HttpPut("{id}/role")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> UpdateRole(int id, [FromBody] UpdateUserRoleDto dto)
    {
        if (id == GetUserId())
            return BadRequest(new { message = "No podés cambiar tu propio rol." });

        var user = await _userRepo.GetByIdAsync(id);
        if (user == null || user.OrganizationId != GetOrganizationId())
            return NotFound(new { message = "Usuario no encontrado." });

        user.RoleId = (int)dto.Role;
        await _userRepo.UpdateAsync(user);

        return Ok(new { message = "Rol actualizado." });
    }

    [HttpPut("{id}/deactivate")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Deactivate(int id)
    {
        if (id == GetUserId())
            return BadRequest(new { message = "No podés desactivar tu propia cuenta." });

        var user = await _userRepo.GetByIdAsync(id);
        if (user == null || user.OrganizationId != GetOrganizationId())
            return NotFound(new { message = "Usuario no encontrado." });

        if (!user.IsActive)
            return BadRequest(new { message = "El usuario ya está inactivo." });

        await _userRepo.DeleteAsync(id);
        return Ok(new { message = "Usuario desactivado." });
    }

    [HttpPut("{id}/activate")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Activate(int id)
    {
        var user = await _userRepo.GetByIdAsync(id);
        if (user == null || user.OrganizationId != GetOrganizationId())
            return NotFound(new { message = "Usuario no encontrado." });

        if (user.IsActive)
            return BadRequest(new { message = "El usuario ya está activo." });

        user.IsActive = true;
        await _userRepo.UpdateAsync(user);
        return Ok(new { message = "Usuario activado." });
    }
}
