namespace Api.Controllers;

using Api.Extensions;
using Api.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.DTOs.Coworking;
using Application.Interfaces;
using Application.Pricing;
using Application.Scheduling;
using Application.Time;
using Domain.Entities;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Administrador")]
public class CoworkingRatesController : ControllerBase
{
    private readonly ICoworkingRateRepository _rateRepo;
    private readonly ISpaceRepository _spaceRepo;
    private readonly IOrganizationRepository _orgRepo;

    public CoworkingRatesController(
        ICoworkingRateRepository rateRepo,
        ISpaceRepository spaceRepo,
        IOrganizationRepository orgRepo)
    {
        _rateRepo = rateRepo;
        _spaceRepo = spaceRepo;
        _orgRepo = orgRepo;
    }

    private int GetOrganizationId() => User.GetOrganizationId();

    private static bool HasCents(decimal value) => value != decimal.Truncate(value);

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var spaces = await _rateRepo.GetSpacesWithRatesAsync(GetOrganizationId());
        return Ok(spaces);
    }

    [HttpPut("space/{spaceId}")]
    [RequireActiveSubscription]
    public async Task<IActionResult> Upsert(int spaceId, [FromBody] UpsertCoworkingRateDto dto)
    {
        var orgId = GetOrganizationId();

        if (dto.HourlyPrice <= 0)
            return BadRequest(new { message = "El precio por hora tiene que ser mayor a cero." });

        if (dto.DailyPrice is <= 0)
            return BadRequest(new { message = "El precio por día tiene que ser mayor a cero, o no enviarse." });

        if (HasCents(dto.HourlyPrice) || (dto.DailyPrice is decimal daily && HasCents(daily)))
            return BadRequest(new { message = "Los precios van en pesos enteros, sin centavos." });

        var space = await _spaceRepo.GetByIdAsync(spaceId, orgId);
        if (space == null)
            return NotFound(new { message = "Espacio no encontrado." });

        if (!space.IsCoworking)
            return BadRequest(new { message = "El espacio no es de tipo coworking." });

        await _rateRepo.UpsertAsync(new CoworkingRate
        {
            OrganizationId = orgId,
            SpaceId = spaceId,
            HourlyPrice = dto.HourlyPrice,
            DailyPrice = dto.DailyPrice,
        });

        var saved = (await _rateRepo.GetBySpaceIdAsync(spaceId, orgId))!;
        return Ok(new { saved.SpaceId, saved.HourlyPrice, saved.DailyPrice, saved.Currency, saved.UpdatedAt });
    }

    [HttpDelete("space/{spaceId}")]
    [RequireActiveSubscription]
    public async Task<IActionResult> Delete(int spaceId)
    {
        var deleted = await _rateRepo.DeleteBySpaceIdAsync(spaceId, GetOrganizationId());

        if (!deleted)
            return NotFound(new { message = "El espacio no tiene tarifa cargada." });

        return Ok(new { message = "Tarifa eliminada." });
    }

    [HttpGet("space/{spaceId}/quote")]
    public async Task<IActionResult> Quote(int spaceId, [FromQuery] DateTime start, [FromQuery] DateTime end)
    {
        var orgId = GetOrganizationId();

        if (start >= end)
            return BadRequest(new { message = "El parámetro 'start' debe ser anterior a 'end'." });

        var space = await _spaceRepo.GetByIdAsync(spaceId, orgId);
        if (space == null)
            return NotFound(new { message = "Espacio no encontrado." });

        var rate = await _rateRepo.GetBySpaceIdAsync(spaceId, orgId);
        if (rate == null)
            return BadRequest(new { message = "El espacio no tiene tarifa cargada." });

        var org = await _orgRepo.GetByIdAsync(orgId);
        var zone = AppTimeZone.Resolve(org?.TimeZoneId);
        var localStart = AppTimeZone.ToLocal(start, zone);
        var localEnd = AppTimeZone.ToLocal(end, zone);

        var outsideHours = BusinessHoursPolicy.Validate(
            space.BusinessHours, space.MinDurationMinutes, space.MaxDurationMinutes, localStart, localEnd);

        if (outsideHours != null)
            return BadRequest(new { message = outsideHours });

        var quote = CoworkingPricing.Quote(rate, space.BusinessHours, localStart, localEnd);
        return Ok(QuoteDto.From(spaceId, start, end, quote));
    }
}
