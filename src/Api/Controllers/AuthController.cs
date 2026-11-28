namespace Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Application.DTOs.Auth;
using Application.Exceptions;
using Application.Interfaces;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    public const string CredentialsPolicy = "auth-credentials";

    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("login")]
    [EnableRateLimiting(CredentialsPolicy)]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        try
        {
            var result = await _authService.LoginAsync(dto);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpPost("external")]
    [EnableRateLimiting(CredentialsPolicy)]
    public async Task<IActionResult> ExternalLogin([FromBody] ExternalLoginDto dto)
    {
        try
        {
            var result = await _authService.ExternalLoginAsync(dto);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshDto dto)
    {
        try
        {
            var result = await _authService.RefreshAsync(dto.RefreshToken);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshDto dto)
    {
        await _authService.LogoutAsync(dto.RefreshToken);
        return Ok(new { message = "Sesión cerrada." });
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> GetCurrentUser()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim == null)
            return Unauthorized();

        var user = await _authService.GetCurrentUserAsync(int.Parse(userIdClaim));
        if (user == null)
            return NotFound();

        return Ok(user);
    }

    [HttpPost("register/external")]
    [EnableRateLimiting(CredentialsPolicy)]
    public async Task<IActionResult> RegisterExternal([FromBody] RegisterExternalDto dto)
    {
        try
        {
            var result = await _authService.RegisterExternalAsync(dto);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpPost("register/organization")]
    [EnableRateLimiting(CredentialsPolicy)]
    public async Task<IActionResult> RegisterOrganization([FromBody] RegisterOrganizationDto dto)
    {
        await _authService.RegisterOrganizationAsync(dto);
        return Ok(new { message = "En unos minutos llega un email con el enlace para activar la cuenta." });
    }

    [HttpPost("activate")]
    [EnableRateLimiting(CredentialsPolicy)]
    public async Task<IActionResult> Activate([FromBody] ActivateAccountDto dto)
    {
        try
        {
            var result = await _authService.ActivateAccountAsync(dto);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting(CredentialsPolicy)]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDto dto)
    {
        await _authService.ForgotPasswordAsync(dto);
        return Ok(new { message = "Se envio un un link al mail para restablecer tu contraseña." });
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting(CredentialsPolicy)]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDto dto)
    {
        try
        {
            await _authService.ResetPasswordAsync(dto);
            return Ok(new { message = "Contraseña restablecida correctamente." });
        }
        catch (Exception ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("confirm-email")]
    [EnableRateLimiting(CredentialsPolicy)]
    public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailDto dto)
    {
        try
        {
            var email = await _authService.ConfirmEmailChangeAsync(dto);
            return Ok(new { message = $"Listo, tu email ahora es {email}.", email });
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
}
