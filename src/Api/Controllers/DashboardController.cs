namespace Api.Controllers;

using Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.Interfaces;
using Application.Scheduling;
using Domain.Enums;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Administrador")]
public class DashboardController : ControllerBase
{
    private readonly IDashboardRepository _dashboardRepo;

    public DashboardController(IDashboardRepository dashboardRepo)
    {
        _dashboardRepo = dashboardRepo;
    }

    private int GetOrganizationId() => User.GetOrganizationId();

    [HttpGet]
    public async Task<IActionResult> GetSummary([FromQuery] DateOnly? date)
    {
        var summary = await _dashboardRepo.GetSummaryAsync(GetOrganizationId(), date);
        return Ok(summary);
    }

    [HttpGet("calendar")]
    public async Task<IActionResult> GetCalendar(
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to,
        [FromQuery] ReservationType? type)
    {
        var invalid = CalendarRange.Validate(from, to);
        if (invalid != null)
            return BadRequest(new { message = invalid });

        var calendar = await _dashboardRepo.GetCalendarAsync(GetOrganizationId(), from, to, type?.ToString());
        return Ok(calendar);
    }
}
