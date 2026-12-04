namespace Api.Controllers;

using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs.Earnings;
using Application.DTOs.Organizations;
using Application.DTOs.Subscriptions;
using Application.Earnings;
using Application.Geo;
using Application.Interfaces;
using Application.Organizations;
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
    private readonly IPlanRepository _planRepo;
    private readonly ISubscriptionBillingService _billing;
    private readonly IFileStorage _storage;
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
        IPlanRepository planRepo,
        ISubscriptionBillingService billing,
        IFileStorage storage,
        IConfiguration config,
        TimeProvider clock)
    {
        _payouts = payouts;
        _subscriptions = subscriptions;
        _planRepo = planRepo;
        _billing = billing;
        _storage = storage;
        _orgRepo = orgRepo;
        _userRepo = userRepo;
        _emailService = emailService;
        _geocoder = geocoder;
        _ledgerRepo = ledgerRepo;
        _config = config;
        _clock = clock;
    }

    private int CurrentUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    private async Task<Organization?> FindOrganizationAsync(int id)
    {
        var org = await _orgRepo.GetByIdAsync(id);
        return org is { ArchivedAt: null } ? org : null;
    }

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
        var subscriptions = await _subscriptions.GetAllByOrganizationAsync();
        return Ok(orgs.Select(o => OrganizationDto.From(o, subscriptions.GetValueOrDefault(o.Id))));
    }

    [HttpGet("subscriptions")]
    public async Task<IActionResult> GetSubscriptions([FromQuery] DateTime? from, [FromQuery] DateTime? to)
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

        var subscriptions = (await _subscriptions.GetAllByOrganizationAsync()).Values;
        var invoices = await _billing.GetAllInvoicesAsync(start, end);
        return Ok(SubscriptionsOverviewDto.Build(subscriptions, invoices, start, end));
    }

    [HttpPost("subscriptions/invoices/{id}/mark-paid")]
    public async Task<IActionResult> MarkInvoicePaid(int id)
    {
        try
        {
            await _billing.MarkPaidAsync(id, CurrentUserId());
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        return Ok(new { message = "Factura marcada como pagada." });
    }

    [HttpGet("plans")]
    public async Task<IActionResult> GetPlans()
    {
        var plans = await _planRepo.GetAllAsync(includeInactive: true);
        return Ok(plans.Select(PlanDto.From));
    }

    [HttpPut("plans/{id}")]
    public async Task<IActionResult> UpdatePlan(int id, [FromBody] UpdatePlanDto dto)
    {
        var plan = await _planRepo.GetByIdAsync(id);
        if (plan == null) return NotFound(new { message = "Plan no encontrado." });

        if (PlanRules.ValidateUpdate(plan, dto) is string error)
            return BadRequest(new { message = error });

        PlanRules.Apply(plan, dto);
        await _planRepo.UpdateAsync(plan);
        return Ok(PlanDto.From((await _planRepo.GetByIdAsync(id))!));
    }

    [HttpGet("organizations/{id}/subscription")]
    public async Task<IActionResult> GetSubscription(int id)
    {
        if (await FindOrganizationAsync(id) == null)
            return NotFound(new { message = "Organización no encontrada." });

        return Ok(await _subscriptions.GetDetailsAsync(id));
    }

    [HttpPut("organizations/{id}/subscription")]
    public async Task<IActionResult> AssignPlan(int id, [FromBody] AssignPlanDto dto)
    {
        if (await FindOrganizationAsync(id) == null)
            return NotFound(new { message = "Organización no encontrada." });

        if (PlanRules.ValidateAssignment(dto) is string error)
            return BadRequest(new { message = error });

        try
        {
            await _subscriptions.AssignPlanAsync(id,
                new PlanAssignment(dto.PlanId, dto.IsComplimentary, dto.CustomMonthlyPrice), CurrentUserId());
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        return Ok(await _subscriptions.GetDetailsAsync(id));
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
            id = await _subscriptions.CreateOrganizationAsync(dto, dto.PlanId, CurrentUserId());
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        var org = await FindOrganizationAsync(id);
        return CreatedAtAction(nameof(GetById), new { id }, OrganizationDto.From(org!, await _subscriptions.GetAsync(id)));
    }

    [HttpGet("organizations/{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var org = await FindOrganizationAsync(id);
        if (org == null) return NotFound(new { message = "Organización no encontrada." });
        return Ok(OrganizationDto.From(org, await _subscriptions.GetAsync(id)));
    }

    [HttpPut("organizations/{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateOrganizationDto dto)
    {
        var org = await FindOrganizationAsync(id);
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
        var updated = await FindOrganizationAsync(id);
        return Ok(OrganizationDto.From(updated!, await _subscriptions.GetAsync(id)));
    }

    [HttpPut("organizations/{id}/deactivate")]
    public async Task<IActionResult> Deactivate(int id)
    {
        var org = await FindOrganizationAsync(id);
        if (org == null) return NotFound(new { message = "Organización no encontrada." });
        if (!org.IsActive) return BadRequest(new { message = "La organización ya está inactiva." });

        await _orgRepo.DeactivateAsync(id);
        await _subscriptions.CancelOnDeactivateAsync(id, CurrentUserId());
        return Ok(new { message = "Organización desactivada." });
    }

    [HttpPut("organizations/{id}/activate")]
    public async Task<IActionResult> Activate(int id)
    {
        var org = await FindOrganizationAsync(id);
        if (org == null) return NotFound(new { message = "Organización no encontrada." });
        if (org.IsActive) return BadRequest(new { message = "La organización ya está activa." });

        await _orgRepo.ActivateAsync(id);
        return Ok(new { message = "Organización reactivada." });
    }

    [HttpGet("organizations/{id}/removal")]
    public async Task<IActionResult> GetRemoval(int id)
    {
        if (await FindOrganizationAsync(id) == null)
            return NotFound(new { message = "Organización no encontrada." });

        return Ok(OrganizationRemovalDto.From(await _orgRepo.GetMoneyHistoryAsync(id)));
    }

    [HttpDelete("organizations/{id}")]
    public async Task<IActionResult> Remove(int id)
    {
        var org = await FindOrganizationAsync(id);
        if (org == null) return NotFound(new { message = "Organización no encontrada." });

        var images = await _orgRepo.DeleteAsync(id);
        if (images != null)
        {
            foreach (var image in images)
                _storage.DeleteImage(image);

            return Ok(new { deleted = true, message = OrganizationRemoval.DeletedMessage });
        }

        if (org.IsActive)
            await _subscriptions.CancelOnDeactivateAsync(id, CurrentUserId());

        await _orgRepo.ArchiveAsync(id, _clock.UtcNow());
        return Ok(new { deleted = false, message = OrganizationRemoval.ArchivedMessage });
    }

    [HttpPost("organizations/{id}/admin")]
    public async Task<IActionResult> CreateFirstAdmin(int id, [FromBody] CreateFirstAdminDto dto)
    {
        var org = await FindOrganizationAsync(id);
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

        var subscription = await _subscriptions.GetAsync(id);
        var trialEndsText = subscription is { Status: SubscriptionStatus.Trial, TrialEndsAt: DateTime trialEndsAt }
            ? SubscriptionSchedule.DateText(trialEndsAt, org.TimeZoneId)
            : null;
        await _emailService.SendWelcomeAdminAsync(dto.Email, dto.FullName, tempPassword, trialEndsText);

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
