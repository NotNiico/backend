namespace Api.Controllers;

using System.Text;
using Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs.Reports;
using Application.Earnings;
using Application.Interfaces;
using Application.Reports;
using Application.Subscriptions;
using Application.Time;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = "Administrador")]
public class ReportsController : ControllerBase
{
    public const string NotIncludedMessage =
        "Los reportes de ocupación no están incluidos en el plan de la organización. Para verlos, se puede cambiar de plan desde Mi plan.";

    private readonly IReportRepository _reports;
    private readonly IOrganizationRepository _orgRepo;
    private readonly ISubscriptionService _subscriptions;
    private readonly TimeProvider _clock;

    public ReportsController(
        IReportRepository reports,
        IOrganizationRepository orgRepo,
        ISubscriptionService subscriptions,
        TimeProvider clock)
    {
        _reports = reports;
        _orgRepo = orgRepo;
        _subscriptions = subscriptions;
        _clock = clock;
    }

    [HttpGet("occupancy")]
    public async Task<IActionResult> GetOccupancy([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var (report, error) = await BuildAsync(from, to);
        return report is null ? error! : Ok(report);
    }

    [HttpGet("occupancy/export")]
    public async Task<IActionResult> ExportOccupancy([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        var (report, error) = await BuildAsync(from, to);
        if (report is null) return error!;

        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: true).GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(OccupancyCsv.Build(report)))
            .ToArray();

        var start = AppTimeZone.ToLocal(report.From, AppTimeZone.Resolve(report.TimeZoneId));
        return File(bytes, "text/csv; charset=utf-8", $"ocupacion-{start:yyyy-MM-dd}.csv");
    }

    private async Task<(OccupancyReportDto? Report, IActionResult? Error)> BuildAsync(DateTime? from, DateTime? to)
    {
        var orgId = User.GetOrganizationId();
        var org = await _orgRepo.GetByIdAsync(orgId);
        if (org == null) return (null, NotFound(new { message = "Organización no encontrada." }));

        if (!(await _subscriptions.GetAccessAsync(orgId)).ReportsEnabled)
            return (null, StatusCode(StatusCodes.Status403Forbidden,
                new { message = NotIncludedMessage, code = PlanLimits.ErrorCode }));

        var zone = AppTimeZone.Resolve(org.TimeZoneId);
        var now = _clock.UtcNow();

        (DateTime From, DateTime To) period;
        if (from is null && to is null)
        {
            period = EarningsPeriod.CurrentMonth(zone, now);
        }
        else if (from is DateTime f && to is DateTime t)
        {
            if (EarningsPeriod.Validate(f, t) is string invalid)
                return (null, BadRequest(new { message = invalid }));
            period = (f, t);
        }
        else
        {
            return (null, BadRequest(new { message = "Indicá 'from' y 'to' juntos, o ninguno para el mes en curso." }));
        }

        var data = await _reports.GetOccupancyDataAsync(orgId, period.From, period.To);
        return (OccupancyCalculator.Build(data, zone, period.From, period.To, now), null);
    }
}
