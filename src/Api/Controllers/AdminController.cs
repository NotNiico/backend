namespace Api.Controllers;

using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs.Earnings;
using Application.DTOs.Organizations;
using Application.Earnings;
using Application.Geo;
using Application.Interfaces;
using Application.Subscriptions;
using Application.Time;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Payments;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "SuperAdmin")]
public class AdminController : ControllerBase
{
    private readonly IOrganizationRepository _orgRepo;
    private readonly IUserRepository _userRepo;
    private readonly IEmailService _emailService;
    private readonly IGeocoder _geocoder;
    private readonly ILedgerRepository _ledgerRepo;
    private readonly IPayoutService _payouts;
    private readonly ISubscriptionService _subscriptions;
    private readonly IConfiguration _config;
    private readonly TimeProvider _clock;

    public AdminController(
        IOrganizationRepository orgRepo,
        IUserRepository userRepo,
        IEmailService emailService,
        IGeocoder geocoder,
        ILedgerRepository ledgerRepo,
        IPayoutService payouts,
        ISubscriptionService subscriptions,
        IConfiguration config,
        TimeProvider clock)
    {
        _payouts = payouts;
        _subscriptions = subscriptions;
        _orgRepo = orgRepo;
        _userRepo = userRepo;
        _emailService = emailService;
        _geocoder = geocoder;
        _ledgerRepo = ledgerRepo;
        _config = config;
        _clock = clock;
    }

    private int CurrentUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    [HttpPost("organizations/{id}/payouts")]
    public async Task<IActionResult> PayOutNow(int id)
    {
        try
        {
            var payout = await _payouts.PayOutNowAsync(id, CurrentUserId());
            return StatusCode(StatusCodes.Status201Created, payout);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("earnings")]
    public async Task<IActionResult> GetEarnings([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        DateTime start, end;
        if (from is null && to is null)
        {
            (start, end) = EarningsPeriod.CurrentMonth(AppTimeZone.Resolve(AppTimeZone.DefaultId), _clock.UtcNow());
        }
        else if (from is DateTime f && to is DateTime t)
        {
            if (EarningsPeriod.Validate(f, t) is string error) return BadRequest(new { message = error });
            (start, end) = (f, t);
        }
        else
        {
            return BadRequest(new { message = "Indicá 'from' y 'to' juntos, o ninguno para el mes en curso." });
        }

        var rows = await _ledgerRepo.GetPlatformSummaryAsync(start, end);
        var available = new Dictionary<int, decimal>();
        foreach (var row in rows)
            available[row.OrganizationId] = await _payouts.AvailableAsync(row.OrganizationId);

        return Ok(PlatformEarningsDto.Build(rows, start, end, CommissionSettings.DefaultPercent(_config), available));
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

        int id;
        try
        {
            id = await _subscriptions.CreateOrganizationAsync(dto, null, CurrentUserId());
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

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

        var plan = (await _subscriptions.GetAsync(id)).Plan;
        if (PlanLimits.CheckFeatures(plan, org.CoworkingPublicEnabled, dto.CoworkingPublicEnabled,
                org.CheckinEnabled, dto.CheckinEnabled) is string planError)
            return BadRequest(new { message = planError });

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
        await _subscriptions.CancelOnDeactivateAsync(id, CurrentUserId());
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
