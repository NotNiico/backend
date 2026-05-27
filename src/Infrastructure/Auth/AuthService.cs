namespace Infrastructure.Auth;

using Application.DTOs.Auth;
using Application.Interfaces;
using Domain.Entities;
using Microsoft.Extensions.Configuration;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IJwtService _jwtService;
    private readonly IRefreshTokenRepository _refreshTokenRepo;
    private readonly IConfiguration _config;

    public AuthService(
        IUserRepository userRepo,
        IJwtService jwtService,
        IRefreshTokenRepository refreshTokenRepo,
        IConfiguration config)
    {
        _userRepo = userRepo;
        _jwtService = jwtService;
        _refreshTokenRepo = refreshTokenRepo;
        _config = config;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        var existing = await _userRepo.GetByEmailAsync(dto.Email);
        if (existing != null)
            throw new Exception("Ya existe un usuario con ese email.");

        var user = new User
        {
            OrganizationId = dto.OrganizationId,
            RoleId = dto.RoleId,
            Email = dto.Email,
            FullName = dto.FullName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password)
        };

        var userId = await _userRepo.CreateAsync(user);
        var created = await _userRepo.GetByIdAsync(userId);

        return await BuildResponseAsync(created!);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await _userRepo.GetByEmailAsync(dto.Email);

        if (user == null || !user.IsActive)
            throw new Exception("Credenciales inválidas.");

        if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new Exception("Credenciales inválidas.");

        return await BuildResponseAsync(user);
    }

    public async Task<AuthResponseDto> RefreshAsync(string refreshToken)
    {
        var stored = await _refreshTokenRepo.GetByTokenAsync(refreshToken);

        if (stored == null || stored.IsRevoked || stored.ExpiresAt < DateTime.UtcNow)
            throw new Exception("Refresh token inválido o expirado.");

        var user = await _userRepo.GetByIdAsync(stored.UserId);
        if (user == null || !user.IsActive)
            throw new Exception("Usuario no encontrado o inactivo.");

        await _refreshTokenRepo.RevokeAsync(refreshToken);

        return await BuildResponseAsync(user);
    }

    public async Task LogoutAsync(string refreshToken)
    {
        await _refreshTokenRepo.RevokeAsync(refreshToken);
    }

    public async Task<UserDto?> GetCurrentUserAsync(int userId)
    {
        var user = await _userRepo.GetByIdAsync(userId);
        if (user == null) return null;

        return new UserDto
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role.Name,
            OrganizationId = user.OrganizationId,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt
        };
    }

    private async Task<AuthResponseDto> BuildResponseAsync(User user)
    {
        var expiryDays = int.Parse(_config["Jwt:RefreshTokenExpiryDays"] ?? "7");
        var rawToken = _jwtService.GenerateRefreshToken();

        await _refreshTokenRepo.CreateAsync(new RefreshToken
        {
            UserId = user.Id,
            Token = rawToken,
            ExpiresAt = DateTime.UtcNow.AddDays(expiryDays)
        });

        return new AuthResponseDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role.Name,
            Token = _jwtService.GenerateToken(user),
            RefreshToken = rawToken
        };
    }
}
