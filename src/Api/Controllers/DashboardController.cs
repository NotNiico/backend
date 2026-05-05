namespace Api.Controllers;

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

    private int GetOrganizationId() =>
        int.Parse(User.FindFirst("OrganizationId")!.Value);

    [HttpGet]
    public async Task<IActionResult> GetSummary()
    {
        var summary = await _dashboardRepo.GetSummaryAsync(GetOrganizationId());
        return Ok(summary);
    }
}
