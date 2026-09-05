namespace Api.Controllers;

using Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.Interfaces;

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
}
