namespace Api.Controllers;

using Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs.Organizations;
using Application.Geo;
using Application.Interfaces;

[ApiController]
[Route("api/organizations")]
[Authorize(Roles = "Administrador")]
public class OrganizationsController : ControllerBase
{
    private readonly IOrganizationRepository _orgRepo;

    public OrganizationsController(IOrganizationRepository orgRepo)
    {
        _orgRepo = orgRepo;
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

        if (Coordinates.Validate(dto.Latitude, dto.Longitude) is string invalid)
            return BadRequest(new { message = invalid });

        if (CoworkingPublishing.Validate(org.CoworkingPublicEnabled, dto.Address, dto.City, dto.Latitude, dto.Longitude) is string unpublishable)
            return BadRequest(new { message = unpublishable });

        await _orgRepo.UpdateLocationAsync(orgId, dto);
        return Ok(new { message = "Ubicación actualizada." });
    }
}
