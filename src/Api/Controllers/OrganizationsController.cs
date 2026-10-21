namespace Api.Controllers;

using System.Text;
using Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs.Earnings;
using Application.DTOs.Organizations;
using Application.Earnings;
using Application.Geo;
using Application.Interfaces;
using Application.Payments;
using Application.Time;
using Infrastructure.Payments;

[ApiController]
[Route("api/organizations")]
[Authorize(Roles = "Administrador")]
public class OrganizationsController : ControllerBase
{
    private readonly IOrganizationRepository _orgRepo;
    private readonly ILedgerRepository _ledgerRepo;
    private readonly IGeocoder _geocoder;
    private readonly IConfiguration _config;
    private readonly TimeProvider _clock;

    public OrganizationsController(
        IOrganizationRepository orgRepo,
        ILedgerRepository ledgerRepo,
        IGeocoder geocoder,
        IConfiguration config,
        TimeProvider clock)
    {
        _orgRepo = orgRepo;
        _ledgerRepo = ledgerRepo;
        _geocoder = geocoder;
        _config = config;
        _clock = clock;
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMine()
    {
        var org = await _orgRepo.GetByIdAsync(User.GetOrganizationId());
        if (org == null) return NotFound(new { message = "Organización no encontrada." });
        return Ok(OrganizationDto.From(org));
    }

    [HttpPut("me/location")]
    public async Task<IActionResult> UpdateMyLocation([FromBody] OrganizationLocationDto dto)
    {
        var orgId = User.GetOrganizationId();
        var org = await _orgRepo.GetByIdAsync(orgId);
        if (org == null) return NotFound(new { message = "Organización no encontrada." });

        if (await LocationGeocoding.PrepareAsync(_geocoder, dto, org.CoworkingPublicEnabled) is string locationError)
            return BadRequest(new { message = locationError });

        await _orgRepo.UpdateLocationAsync(orgId, dto);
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
