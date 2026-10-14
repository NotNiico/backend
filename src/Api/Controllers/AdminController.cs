namespace Api.Controllers;

using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs.Organizations;
using Application.Geo;
using Application.Interfaces;
using Application.Time;
using Domain.Entities;
using Domain.Enums;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "SuperAdmin")]
public class AdminController : ControllerBase
{
    private readonly IOrganizationRepository _orgRepo;
    private readonly IUserRepository _userRepo;
    private readonly IEmailService _emailService;

    public AdminController(
        IOrganizationRepository orgRepo,
        IUserRepository userRepo,
        IEmailService emailService)
    {
        _orgRepo = orgRepo;
        _userRepo = userRepo;
        _emailService = emailService;
    }

    [HttpGet("organizations")]
    public async Task<IActionResult> GetAll()
    {
        var orgs = await _orgRepo.GetAllAsync();
        return Ok(orgs.Select(ToDto));
    }

    [HttpPost("organizations")]
    public async Task<IActionResult> Create([FromBody] CreateOrganizationDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.TimeZoneId) && !AppTimeZone.IsValidId(dto.TimeZoneId))
            return BadRequest(new { message = $"La zona horaria '{dto.TimeZoneId}' no es válida." });

        if (Coordinates.Validate(dto.Latitude, dto.Longitude) is string invalid)
            return BadRequest(new { message = invalid });

        if (CoworkingPublishing.Validate(dto.CoworkingPublicEnabled, dto.Address, dto.City, dto.Latitude, dto.Longitude) is string unpublishable)
            return BadRequest(new { message = unpublishable });

        var id = await _orgRepo.CreateAsync(dto);
        var org = await _orgRepo.GetByIdAsync(id);
        return CreatedAtAction(nameof(GetById), new { id }, ToDto(org!));
    }

    [HttpGet("organizations/{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var org = await _orgRepo.GetByIdAsync(id);
        if (org == null) return NotFound(new { message = "Organización no encontrada." });
        return Ok(ToDto(org));
    }

    [HttpPut("organizations/{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateOrganizationDto dto)
    {
        var org = await _orgRepo.GetByIdAsync(id);
        if (org == null) return NotFound(new { message = "Organización no encontrada." });

        dto.TimeZoneId = string.IsNullOrWhiteSpace(dto.TimeZoneId) ? org.TimeZoneId : dto.TimeZoneId;
        if (!AppTimeZone.IsValidId(dto.TimeZoneId))
            return BadRequest(new { message = $"La zona horaria '{dto.TimeZoneId}' no es válida." });

        if (Coordinates.Validate(dto.Latitude, dto.Longitude) is string invalid)
            return BadRequest(new { message = invalid });

        if (CoworkingPublishing.Validate(dto.CoworkingPublicEnabled, dto.Address, dto.City, dto.Latitude, dto.Longitude) is string unpublishable)
            return BadRequest(new { message = unpublishable });

        await _orgRepo.UpdateAsync(id, dto);
        return Ok(new { message = "Organización actualizada." });
    }

    [HttpPut("organizations/{id}/deactivate")]
    public async Task<IActionResult> Deactivate(int id)
    {
        var org = await _orgRepo.GetByIdAsync(id);
        if (org == null) return NotFound(new { message = "Organización no encontrada." });
        if (!org.IsActive) return BadRequest(new { message = "La organización ya está inactiva." });

        await _orgRepo.DeactivateAsync(id);
        return Ok(new { message = "Organización desactivada." });
    }

    [HttpPost("organizations/{id}/admin")]
    public async Task<IActionResult> CreateFirstAdmin(int id, [FromBody] CreateFirstAdminDto dto)
    {
        var org = await _orgRepo.GetByIdAsync(id);
        if (org == null || !org.IsActive)
            return NotFound(new { message = "Organización no encontrada o inactiva." });

        var existing = await _userRepo.GetByEmailAsync(dto.Email);
        if (existing != null)
            return Conflict(new { message = "Ya existe un usuario con ese email." });

        var tempPassword = GenerateTemporaryPassword();

        var user = new User
        {
            OrganizationId = id,
            RoleId = (int)RoleType.Administrador,
            Email = dto.Email,
            FullName = dto.FullName,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(tempPassword),
            IsActive = true,
            MustChangePassword = true
        };

        await _userRepo.CreateAsync(user);
        await _emailService.SendWelcomeAdminAsync(dto.Email, dto.FullName, tempPassword);

        return Ok(new { message = $"Administrador creado. Email de bienvenida enviado a {dto.Email}." });
    }

    private static OrganizationDto ToDto(Organization o) => new()
    {
        Id = o.Id,
        Name = o.Name,
        Type = o.Type,
        IsActive = o.IsActive,
        CoworkingPublicEnabled = o.CoworkingPublicEnabled,
        CheckinEnabled = o.CheckinEnabled,
        TimeZoneId = o.TimeZoneId,
        Address = o.Address,
        Neighborhood = o.Neighborhood,
        City = o.City,
        Latitude = o.Latitude,
        Longitude = o.Longitude,
        CreatedAt = o.CreatedAt,
        UserCount = o.UserCount
    };

    private static string GenerateTemporaryPassword()
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghjkmnpqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "!@#$%&*";
        const string all = upper + lower + digits + symbols;

        var chars = new List<char>
        {
            upper[RandomNumberGenerator.GetInt32(upper.Length)],
            lower[RandomNumberGenerator.GetInt32(lower.Length)],
            digits[RandomNumberGenerator.GetInt32(digits.Length)],
            symbols[RandomNumberGenerator.GetInt32(symbols.Length)]
        };

        for (int i = 4; i < 16; i++)
            chars.Add(all[RandomNumberGenerator.GetInt32(all.Length)]);

        for (int i = chars.Count - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(i + 1);
            (chars[i], chars[j]) = (chars[j], chars[i]);
        }

        return new string(chars.ToArray());
    }
}
