namespace Api.Controllers;

using System.Security.Claims;
using System.Text;
using Api.Extensions;
using Api.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Application.DTOs;
using Application.DTOs.Customers;
using Application.DTOs.Earnings;
using Application.DTOs.Organizations;
using Application.DTOs.Payouts;
using Application.DTOs.Subscriptions;
using Application.Earnings;
using Application.Geo;
using Application.Interfaces;
using Application.Payments;
using Application.Payouts;
using Application.Subscriptions;
using Application.Time;
using Domain.Enums;
using Infrastructure.Payments;

[ApiController]
[Route("api/organizations")]
[Authorize(Roles = "Administrador")]
public class OrganizationsController : ControllerBase
{
    private readonly IOrganizationRepository _orgRepo;
    private readonly ILedgerRepository _ledgerRepo;
    private readonly ICustomerRepository _customers;
    private readonly IReservationRepository _reservations;
    private readonly IPayoutAccountService _payoutAccounts;
    private readonly IGeocoder _geocoder;
    private readonly ISubscriptionService _subscriptions;
    private readonly ISubscriptionBillingService _billing;
    private readonly IPlanRepository _planRepo;
    private readonly IConfiguration _config;
    private readonly TimeProvider _clock;

    public OrganizationsController(
        IOrganizationRepository orgRepo,
        ILedgerRepository ledgerRepo,
        ICustomerRepository customers,
        IReservationRepository reservations,
        IPayoutAccountService payoutAccounts,
        IGeocoder geocoder,
        ISubscriptionService subscriptions,
        ISubscriptionBillingService billing,
        IPlanRepository planRepo,
        IConfiguration config,
        TimeProvider clock)
    {
        _orgRepo = orgRepo;
        _ledgerRepo = ledgerRepo;
        _customers = customers;
        _reservations = reservations;
        _payoutAccounts = payoutAccounts;
        _geocoder = geocoder;
        _subscriptions = subscriptions;
        _billing = billing;
        _planRepo = planRepo;
        _config = config;
        _clock = clock;
    }

    [HttpGet("me/subscription")]
    public async Task<IActionResult> GetMySubscription() =>
        Ok(await _subscriptions.GetDetailsAsync(User.GetOrganizationId()));

    [HttpPost("me/subscription/pay")]
    [EnableRateLimiting(AuthController.CredentialsPolicy)]
    public Task<IActionResult> PaySubscription([FromBody] PaySubscriptionDto dto) =>
        BillingAsync(orgId => _billing.PayAsync(orgId, dto.PlanId, dto.Card?.ToCard()));

    [HttpPut("me/subscription/plan")]
    [EnableRateLimiting(AuthController.CredentialsPolicy)]
    public Task<IActionResult> ChangePlan([FromBody] ChangePlanDto dto) =>
        BillingAsync(orgId => _billing.ChangePlanAsync(orgId, dto.PlanId, dto.Card?.ToCard(), CurrentUserId()));

    [HttpPut("me/subscription/card")]
    [EnableRateLimiting(AuthController.CredentialsPolicy)]
    public Task<IActionResult> UpdateCard([FromBody] UpdateCardDto dto) =>
        BillingAsync(orgId => _billing.UpdateCardAsync(orgId, dto.Card.ToCard()));

    [HttpPut("me/subscription/cancellation")]
    public Task<IActionResult> SetCancellation([FromBody] CancellationDto dto) =>
        BillingAsync(orgId => _billing.SetCancellationAsync(orgId, dto.Cancel, CurrentUserId()));

    [HttpGet("me/subscription/invoices")]
    public async Task<IActionResult> GetMyInvoices()
    {
        var invoices = await _billing.GetInvoicesAsync(User.GetOrganizationId());
        return Ok(invoices.Select(InvoiceDto.From));
    }

    private int CurrentUserId() => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    private async Task<IActionResult> BillingAsync(Func<int, Task> action)
    {
        var orgId = User.GetOrganizationId();
        try
        {
            await action(orgId);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message, subscription = await _subscriptions.GetDetailsAsync(orgId) });
        }

        return Ok(await _subscriptions.GetDetailsAsync(orgId));
    }

    [HttpGet("me/plans")]
    public async Task<IActionResult> GetPlans()
    {
        var plans = await _planRepo.GetAllAsync(includeInactive: false);
        return Ok(plans.Select(PlanDto.From));
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMine()
    {
        var org = await _orgRepo.GetByIdAsync(User.GetOrganizationId());
        if (org == null) return NotFound(new { message = "Organización no encontrada." });
        return Ok(OrganizationDto.From(org));
    }

    [HttpPut("me/location")]
    [RequireActiveSubscription]
    public async Task<IActionResult> UpdateMyLocation([FromBody] OrganizationLocationDto dto)
    {
        var orgId = User.GetOrganizationId();
        var org = await _orgRepo.GetByIdAsync(orgId);
        if (org == null) return NotFound(new { message = "Organización no encontrada." });

        if (await LocationGeocoding.PrepareAsync(_geocoder, dto, org.CoworkingPublicEnabled) is string locationError)
            return BadRequest(new { message = locationError });

        await _orgRepo.UpdateLocationAsync(orgId, dto);

        var plan = (await _subscriptions.GetAsync(orgId)).Plan;
        if (CoworkingPublishing.ActivatesWithLocation(
                plan.CoworkingEnabled,
                org.CoworkingPublicEnabled,
                CoworkingPublishing.HasLocation(org.Address, org.City, org.Latitude, org.Longitude),
                CoworkingPublishing.HasLocation(dto.Address, dto.City, dto.Latitude, dto.Longitude)))
            await _orgRepo.UpdateServicesAsync(orgId, new OrganizationServicesDto
            {
                CoworkingPublicEnabled = true,
                CheckinEnabled = org.CheckinEnabled
            });

        var updated = await _orgRepo.GetByIdAsync(orgId);
        return Ok(OrganizationDto.From(updated!));
    }

    [HttpPut("me/services")]
    [RequireActiveSubscription]
    public async Task<IActionResult> UpdateMyServices([FromBody] OrganizationServicesDto dto)
    {
        var orgId = User.GetOrganizationId();
        var org = await _orgRepo.GetByIdAsync(orgId);
        if (org == null) return NotFound(new { message = "Organización no encontrada." });

        var plan = (await _subscriptions.GetAsync(orgId)).Plan;
        if (PlanLimits.CheckFeatures(plan, org.CoworkingPublicEnabled, dto.CoworkingPublicEnabled,
                org.CheckinEnabled, dto.CheckinEnabled) is string planError)
            return StatusCode(StatusCodes.Status403Forbidden, new { message = planError, code = PlanLimits.ErrorCode });

        if (CoworkingPublishing.Validate(dto.CoworkingPublicEnabled, org.Address, org.City, org.Latitude, org.Longitude) is string locationError)
            return BadRequest(new { message = locationError });

        await _orgRepo.UpdateServicesAsync(orgId, dto);
        var updated = await _orgRepo.GetByIdAsync(orgId);
        return Ok(OrganizationDto.From(updated!));
    }

    [HttpGet("me/earnings")]
    public async Task<IActionResult> GetMyEarnings([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? spaceId)
    {
        var orgId = User.GetOrganizationId();
        var org = await _orgRepo.GetByIdAsync(orgId);
        if (org == null) return NotFound(new { message = "Organización no encontrada." });

        var zone = AppTimeZone.Resolve(org.TimeZoneId);
        if (ResolvePeriod(from, to, zone) is not { } period)
            return BadRequest(new { message = PeriodError(from, to) });

        var now = _clock.UtcNow();
        var movements = await _ledgerRepo.GetMovementsAsync(orgId, period.From, period.To, spaceId);
        var balance = EarningsBalance.Compute(await _ledgerRepo.GetBalanceRowsAsync(orgId), now);

        return Ok(new EarningsDto
        {
            From = period.From,
            To = period.To,
            CommissionPercent = PlatformFee.Resolve(org, CommissionSettings.DefaultPercent(_config)),
            Summary = EarningsSummary.From(movements),
            Balance = EarningsBalanceDto.From(balance),
            PayoutAccount = await _payoutAccounts.GetActiveAsync(orgId),
            NextPayout = new NextPayoutDto
            {
                Date = PayoutSchedule.NextCutoffUtc(zone, now),
                EstimatedAmount = Math.Max(0, balance.Available),
            },
            Movements = movements,
        });
    }

    [HttpGet("me/earnings/export")]
    public async Task<IActionResult> ExportMyEarnings([FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] int? spaceId)
    {
        var orgId = User.GetOrganizationId();
        var org = await _orgRepo.GetByIdAsync(orgId);
        if (org == null) return NotFound(new { message = "Organización no encontrada." });

        var zone = AppTimeZone.Resolve(org.TimeZoneId);
        if (ResolvePeriod(from, to, zone) is not { } period)
            return BadRequest(new { message = PeriodError(from, to) });

        var movements = await _ledgerRepo.GetMovementsAsync(orgId, period.From, period.To, spaceId);
        var csv = EarningsCsv.Build(movements, zone);
        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(csv))
            .ToArray();

        var month = AppTimeZone.ToLocal(period.From, zone);
        return File(bytes, "text/csv; charset=utf-8", $"ingresos-{month:yyyy-MM}.csv");
    }

    [HttpGet("me/payout-account")]
    public async Task<IActionResult> GetMyPayoutAccount()
    {
        var account = await _payoutAccounts.GetActiveAsync(User.GetOrganizationId());
        return Ok(new PayoutAccountResponse { Account = account });
    }

    [HttpPut("me/payout-account")]
    [RequireActiveSubscription]
    [EnableRateLimiting(AuthController.CredentialsPolicy)]
    public async Task<IActionResult> UpdateMyPayoutAccount([FromBody] UpdatePayoutAccountDto dto)
    {
        try
        {
            var userId = CurrentUserId();
            var account = await _payoutAccounts.ReplaceAsync(User.GetOrganizationId(), userId, dto);
            return Ok(new PayoutAccountResponse { Account = account });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("me/customers")]
    public async Task<IActionResult> GetMyCustomers(
        [FromQuery] string? search,
        [FromQuery] CustomerSortField? sortBy,
        [FromQuery] SortDirection? sortDir,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 20;

        var result = await _customers.GetPagedAsync(
            User.GetOrganizationId(), search,
            sortBy ?? CustomerSortField.LastReservation, sortDir ?? SortDirection.Desc,
            _clock.UtcNow(), page, pageSize);

        return Ok(new
        {
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.TotalPages,
            result.Items
        });
    }

    [HttpGet("me/customers/{userId}")]
    public async Task<IActionResult> GetMyCustomer(int userId)
    {
        var orgId = User.GetOrganizationId();
        var now = _clock.UtcNow();

        var customer = await _customers.GetByIdAsync(orgId, userId, now);
        if (customer == null) return NotFound(new { message = "Cliente no encontrado." });

        var reservations = await _reservations.GetFilteredAsync(
            orgId, userId, null, null, null, null, null, null, ReservationOrigin.Coworking, now, 1, 100);

        return Ok(new CustomerDetailDto
        {
            Customer = customer,
            Reservations = reservations.Items.Select(ReservationWithPaymentDto.From).ToList()
        });
    }

    private (DateTime From, DateTime To)? ResolvePeriod(DateTime? from, DateTime? to, TimeZoneInfo zone)
    {
        if (from is null && to is null) return EarningsPeriod.CurrentMonth(zone, _clock.UtcNow());
        if (from is not DateTime f || to is not DateTime t) return null;
        return EarningsPeriod.Validate(f, t) is null ? (f, t) : null;
    }

    private static string PeriodError(DateTime? from, DateTime? to) =>
        from is DateTime f && to is DateTime t
            ? EarningsPeriod.Validate(f, t)!
            : "Indicá 'from' y 'to' juntos, o ninguno para el mes en curso.";
}
