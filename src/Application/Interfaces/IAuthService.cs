namespace Application.Interfaces;

using Application.DTOs;
using Application.DTOs.Auth;

public interface IAuthService
{
    Task<AuthResponseDto> LoginAsync(LoginDto dto);
    Task<AuthResponseDto> ExternalLoginAsync(ExternalLoginDto dto);
    Task<AuthResponseDto> RefreshAsync(string refreshToken);
    Task LogoutAsync(string refreshToken);
    Task<UserDto?> GetCurrentUserAsync(int userId);
    Task<AuthResponseDto> RegisterExternalAsync(RegisterExternalDto dto);
    Task RegisterOrganizationAsync(RegisterOrganizationDto dto);
    Task<AuthResponseDto> ActivateAccountAsync(ActivateAccountDto dto);
    Task ForgotPasswordAsync(ForgotPasswordDto dto);
    Task ResetPasswordAsync(ResetPasswordDto dto);
    Task<AuthResponseDto> ChangePasswordAsync(int userId, ChangePasswordDto dto);
    Task RequestEmailChangeAsync(int userId, string newEmail, string? currentPassword);
    Task<string> ConfirmEmailChangeAsync(ConfirmEmailDto dto);
    Task CancelEmailChangeAsync(int userId);
}