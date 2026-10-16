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
    private readonly IGeocoder _geocoder;

    public AdminController(
        IOrganizationRepository orgRepo,
        IUserRepository userRepo,
        IEmailService emailService,
        IGeocoder geocoder)
    {
        _orgRepo = orgRepo;
        _userRepo = userRepo;
        _emailService = emailService;
        _geocoder = geocoder;
    }

    [HttpGet("organizations")]
    public async Task<IActionResult> GetAll()
    {
        var orgs = await _orgRepo.GetAllAsync();
        return Ok(orgs.Select(OrganizationDto.From));
    }

    [HttpPost("organizations")]
    public async Task<IActionResult> Create([FromBody] CreateOrganizationDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.TimeZoneId) && !AppTimeZone.IsValidId(dto.TimeZoneId))
            return BadRequest(new { message = $"La zona horaria '{dto.TimeZoneId}' no es válida." });

        if (await LocationGeocoding.PrepareAsync(_geocoder, dto, dto.CoworkingPublicEnabled) is string locationError)
            return BadRequest(new { message = locationError });

        var id = await _orgRepo.CreateAsync(dto);
        var org = await _orgRepo.GetByIdAsync(id);
        return CreatedAtAction(nameof(GetById), new { id }, OrganizationDto.From(org!));
    }

    [HttpGet("organizations/{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var org = await _orgRepo.GetByIdAsync(id);
        if (org == null) return NotFound(new { message = "Organización no encontrada." });
        return Ok(OrganizationDto.From(org));
    }

    [HttpPut("organizations/{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateOrganizationDto dto)
    {
        var org = await _orgRepo.GetByIdAsync(id);
        if (org == null) return NotFound(new { message = "Organización no encontrada." });

        dto.TimeZoneId = string.IsNullOrWhiteSpace(dto.TimeZoneId) ? org.TimeZoneId : dto.TimeZoneId;
        if (!AppTimeZone.IsValidId(dto.TimeZoneId))
            return BadRequest(new { message = $"La zona horaria '{dto.TimeZoneId}' no es válida." });

        if (await LocationGeocoding.PrepareAsync(_geocoder, dto, dto.CoworkingPublicEnabled) is string locationError)
            return BadRequest(new { message = locationError });

        await _orgRepo.UpdateAsync(id, dto);
        var updated = await _orgRepo.GetByIdAsync(id);
        return Ok(OrganizationDto.From(updated!));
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
