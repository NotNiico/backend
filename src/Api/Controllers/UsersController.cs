namespace Api.Controllers;

using System.Security.Claims;
using Api.Extensions;
using Api.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Application.DTOs;
using Application.DTOs.Auth;
using Application.DTOs.Users;
using Application.Exceptions;
using Application.Interfaces;
using Application.Security;
using Application.Subscriptions;
using Application.Time;
using Domain.Entities;
using Domain.Enums;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IUserRepository _userRepo;
    private readonly IUserTokenRepository _userTokenRepo;
    private readonly IOrganizationRepository _orgRepo;
    private readonly IEmailService _emailService;
    private readonly IAuthService _authService;
    private readonly ISubscriptionService _subscriptions;
    private readonly IConfiguration _config;
    private readonly TimeProvider _clock;

    public UsersController(
        IUserRepository userRepo,
        IUserTokenRepository userTokenRepo,
        IOrganizationRepository orgRepo,
        IEmailService emailService,
        IAuthService authService,
        ISubscriptionService subscriptions,
        IConfiguration config,
        TimeProvider clock)
    {
        _userRepo = userRepo;
        _userTokenRepo = userTokenRepo;
        _orgRepo = orgRepo;
        _emailService = emailService;
        _authService = authService;
        _subscriptions = subscriptions;
        _config = config;
        _clock = clock;
    }

    private Task<string?> CheckUserLimitAsync() =>
        _subscriptions.CheckLimitAsync(GetOrganizationId(), PlanLimit.Users);

    private int GetOrganizationId() => User.GetOrganizationId();

    private int GetUserId() =>
        int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    private bool IsAdmin() => User.IsInRole("Administrador");

    private static UserDto ToDto(User u) => new()
    {
        Id = u.Id,
        FullName = u.FullName,
        Email = u.Email,
        Role = u.Role?.Name ?? string.Empty,
        OrganizationId = u.OrganizationId,
        IsActive = u.IsActive,
        MustChangePassword = u.MustChangePassword,
        HasPassword = u.HasPassword,
        InvitationPending = !u.IsActive && u.HasPendingInvitation,
        CreatedAt = u.CreatedAt
    };

    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        var user = await _userRepo.GetByIdAsync(GetUserId());
        if (user == null) return NotFound();

        var dto = ToDto(user);
        dto.PendingEmail = user.PendingEmail;
        if (user.OrganizationId is int orgId)
        {
            var organization = await _orgRepo.GetByIdAsync(orgId);
            dto.OrganizationName = organization?.Name;
            var access = organization != null ? await _subscriptions.GetAccessAsync(orgId) : null;
            dto.OrganizationCoworkingEnabled = access?.CoworkingEnabled ?? false;
            dto.OrganizationReportsEnabled = access?.ReportsEnabled ?? false;
        }

        return Ok(dto);
    }

    [HttpPut("me")]
    [EnableRateLimiting(AuthController.CredentialsPolicy)]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateProfileDto dto)
    {
        var userId = GetUserId();
        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null) return NotFound();

        var newEmail = dto.Email.Trim();
        var emailChanged = !string.Equals(user.Email, newEmail, StringComparison.OrdinalIgnoreCase);

        if (emailChanged)
        {
            try
            {
                await _authService.RequestEmailChangeAsync(userId, newEmail, dto.CurrentPassword);
            }
            catch (EmailInUseException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        user.FullName = dto.FullName;
        await _userRepo.UpdateAsync(user);

        return Ok(new
        {
            message = emailChanged
                ? $"Te enviamos un enlace a {newEmail} para confirmar el cambio. Hasta que lo confirmes, seguís ingresando con {user.Email}."
                : "Perfil actualizado.",
            pendingEmail = emailChanged ? newEmail : user.PendingEmail
        });
    }

    [HttpDelete("me/pending-email")]
    public async Task<IActionResult> CancelPendingEmail()
    {
        await _authService.CancelEmailChangeAsync(GetUserId());
        return Ok(new { message = "Se canceló el cambio de email." });
    }

    [HttpPut("me/password")]
    [EnableRateLimiting(AuthController.CredentialsPolicy)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        try
        {
            var result = await _authService.ChangePasswordAsync(GetUserId(), dto);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? role,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 20;

        if (status != null && status is not ("active" or "inactive" or "invited"))
            return BadRequest(new { message = "Estado inválido. Valores permitidos: active, inactive, invited." });

        var result = await _userRepo.GetAllByOrganizationAsync(GetOrganizationId(), search, role, status, page, pageSize);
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
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> UpdateRole(int id, [FromBody] UpdateUserRoleDto dto)
    {
        if (id == GetUserId())
            return BadRequest(new { message = "No podés cambiar tu propio rol." });

        // Un usuario de la organización solo puede ser Administrador o Empleado.
        if (dto.Role is not (RoleType.Administrador or RoleType.Empleado))
            return BadRequest(new { message = "Rol inválido. Los roles asignables son Administrador y Empleado." });

        var user = await _userRepo.GetByIdAsync(id);
        if (user == null || user.OrganizationId != GetOrganizationId())
            return NotFound(new { message = "Usuario no encontrado." });

        user.RoleId = (int)dto.Role;
        await _userRepo.UpdateAsync(user);
        
        return Ok(new { message = "Rol actualizado." });
    }

    [HttpPut("{id}/deactivate")]
    [RequireActiveSubscription]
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
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Activate(int id)
    {
        var user = await _userRepo.GetByIdAsync(id);
        if (user == null || user.OrganizationId != GetOrganizationId())
            return NotFound(new { message = "Usuario no encontrado." });

        if (user.IsActive)
            return BadRequest(new { message = "El usuario ya está activo." });

        if (!user.HasPendingInvitation && await CheckUserLimitAsync() is string planError)
            return BadRequest(new { message = planError, code = PlanLimits.ErrorCode });

        user.IsActive = true;
        await _userRepo.UpdateAsync(user);
        return Ok(new { message = "Usuario activado." });
    }

    [HttpPost("invite")]
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Invite([FromBody] InviteUserDto dto)
    {
        // Los EmpleadoExterno nunca se invitan: se auto-registran en la web pública de coworking.
        if (dto.Role != RoleType.Empleado)
            return BadRequest(new { message = "Solo se puede invitar con rol Empleado." });

        var existing = await _userRepo.GetByEmailAsync(dto.Email);
        if (existing != null)
            return Conflict(new { message = "Ya existe un usuario con ese email." });

        var orgId = GetOrganizationId();
        var org = await _orgRepo.GetByIdAsync(orgId);
        if (org == null)
            return NotFound(new { message = "Organización no encontrada." });

        if (await CheckUserLimitAsync() is string planError)
            return BadRequest(new { message = planError, code = PlanLimits.ErrorCode });

        var user = new User
        {
            OrganizationId = orgId,
            RoleId = (int)dto.Role,
            Email = dto.Email,
            FullName = dto.FullName,
            PasswordHash = string.Empty,
            IsActive = false,
            MustChangePassword = true
        };

        var userId = await _userRepo.CreateAsync(user);
        var (token, hash) = OneTimeToken.New();
        await _userTokenRepo.IssueAsync(userId, UserTokenPurpose.Invitation, hash, _clock.UtcNow().AddHours(72));

        var baseUrl = _config["Frontend:BaseUrl"] ?? "http://localhost:5173";
        var activationLink = $"{baseUrl}/activate?token={Uri.EscapeDataString(token)}";
        await _emailService.SendInvitationAsync(dto.Email, dto.FullName, org.Name, activationLink);

        return Ok(new { message = $"Invitación enviada a {dto.Email}." });
    }

    [HttpPost("{id}/resend-invite")]
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> ResendInvite(int id)
    {
        var user = await _userRepo.GetByIdAsync(id);
        if (user == null || user.OrganizationId != GetOrganizationId())
            return NotFound(new { message = "Usuario no encontrado." });

        if (user.IsActive)
            return BadRequest(new { message = "El usuario ya activó su cuenta." });

        if (!user.HasPendingInvitation && await CheckUserLimitAsync() is string planError)
            return BadRequest(new { message = planError, code = PlanLimits.ErrorCode });

        var orgId = GetOrganizationId();
        var org = await _orgRepo.GetByIdAsync(orgId);
        if (org == null)
            return NotFound(new { message = "Organización no encontrada." });

        var (token, hash) = OneTimeToken.New();
        await _userTokenRepo.IssueAsync(user.Id, UserTokenPurpose.Invitation, hash, _clock.UtcNow().AddHours(72));

        var baseUrl = _config["Frontend:BaseUrl"] ?? "http://localhost:5173";
        var activationLink = $"{baseUrl}/activate?token={Uri.EscapeDataString(token)}";
        await _emailService.SendInvitationAsync(user.Email, user.FullName, org.Name, activationLink);

        return Ok(new { message = $"Invitación reenviada a {user.Email}." });
    }
}
