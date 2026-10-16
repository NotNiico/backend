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
    private readonly IGeocoder _geocoder;

    public OrganizationsController(IOrganizationRepository orgRepo, IGeocoder geocoder)
    {
        _orgRepo = orgRepo;
        _geocoder = geocoder;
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
}
