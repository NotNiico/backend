namespace Infrastructure.Auth;

using Application.DTOs.Auth;
using Application.Interfaces;
using Domain.Entities;

public class AuthService : IAuthService
{
    private readonly IUserRepository _userRepo;
    private readonly IJwtService _jwtService;

    public AuthService(IUserRepository userRepo, IJwtService jwtService)
    {
        _userRepo = userRepo;
        _jwtService = jwtService;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterDto dto)
    {
        // Verificar que el email no exista
        var existing = await _userRepo.GetByEmailAsync(dto.Email);
        if (existing != null)
            throw new Exception("Ya existe un usuario con ese email.");

        // Crear el usuario con password hasheado
        var user = new User
        {
            OrganizationId = dto.OrganizationId,
            RoleId = dto.RoleId,
            Email = dto.Email,
            FullName = dto.FullName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password)
        };

        var userId = await _userRepo.CreateAsync(user);

        // Recuperar el usuario completo (con rol)
        var created = await _userRepo.GetByIdAsync(userId);

        return new AuthResponseDto
        {
            UserId = created!.Id,
            FullName = created.FullName,
            Email = created.Email,
            Role = created.Role.Name,
            Token = _jwtService.GenerateToken(created)
        };
    }

    public async Task<AuthResponseDto> LoginAsync(LoginDto dto)
    {
        var user = await _userRepo.GetByEmailAsync(dto.Email);

        if (user == null || !user.IsActive)
            throw new Exception("Credenciales inválidas.");

        if (!BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new Exception("Credenciales inválidas.");

        return new AuthResponseDto
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email,
            Role = user.Role.Name,
            Token = _jwtService.GenerateToken(user)
        };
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
}