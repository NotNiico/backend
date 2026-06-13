namespace Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Administrador")]
public class CoworkingRatesController : ControllerBase
{
    private readonly ICoworkingRateRepository _rateRepo;
    private readonly ISpaceRepository _spaceRepo;

    public CoworkingRatesController(
        ICoworkingRateRepository rateRepo,
        ISpaceRepository spaceRepo)
    {
        _rateRepo = rateRepo;
        _spaceRepo = spaceRepo;
    }

    private static readonly string[] ValidPeriods = { "Hora", "Día", "Semana", "Mes" };

    private int GetOrganizationId() =>
        int.Parse(User.FindFirst("OrganizationId")!.Value);

    private static CoworkingRateDto ToDto(CoworkingRate r) => new()
    {
        Id = r.Id,
        SpaceId = r.SpaceId,
        SpaceName = r.Space?.Name,
        Period = r.Period,
        Price = r.Price,
        Currency = r.Currency,
        IsActive = r.IsActive
    };

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var orgId = GetOrganizationId();
        var rates = await _rateRepo.GetAllByOrganizationAsync(orgId);
        return Ok(rates.Select(ToDto));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var orgId = GetOrganizationId();
        var rate = await _rateRepo.GetByIdAsync(id, orgId);

        if (rate == null)
            return NotFound(new { message = "Tarifa no encontrada." });

        return Ok(ToDto(rate));
    }

    [HttpGet("space/{spaceId}")]
    public async Task<IActionResult> GetBySpace(int spaceId)
    {
        var orgId = GetOrganizationId();
        var rates = await _rateRepo.GetBySpaceIdAsync(spaceId, orgId);
        return Ok(rates.Select(ToDto));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateCoworkingRateDto dto)
    {
        var orgId = GetOrganizationId();

        if (!ValidPeriods.Contains(dto.Period))
            return BadRequest(new { message = $"Período inválido. Valores permitidos: {string.Join(", ", ValidPeriods)}." });

        var space = await _spaceRepo.GetByIdAsync(dto.SpaceId, orgId);
        if (space == null)
            return BadRequest(new { message = "Espacio no encontrado." });

        if (!space.IsCoworking)
            return BadRequest(new { message = "El espacio no es de tipo coworking." });

        var rate = new CoworkingRate
        {
            OrganizationId = orgId,
            SpaceId = dto.SpaceId,
            Period = dto.Period,
            Price = dto.Price,
            Currency = dto.Currency
        };

        var id = await _rateRepo.CreateAsync(rate);
        var created = await _rateRepo.GetByIdAsync(id, orgId);

        return CreatedAtAction(nameof(GetById), new { id }, ToDto(created!));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCoworkingRateDto dto)
    {
        var orgId = GetOrganizationId();

        if (!ValidPeriods.Contains(dto.Period))
            return BadRequest(new { message = $"Período inválido. Valores permitidos: {string.Join(", ", ValidPeriods)}." });

        var existing = await _rateRepo.GetByIdAsync(id, orgId);

        if (existing == null)
            return NotFound(new { message = "Tarifa no encontrada." });

        existing.Period = dto.Period;
        existing.Price = dto.Price;
        existing.Currency = dto.Currency;
        existing.IsActive = dto.IsActive;

        await _rateRepo.UpdateAsync(existing, orgId);
        return Ok(new { message = "Tarifa actualizada." });
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var orgId = GetOrganizationId();
        var result = await _rateRepo.DeleteAsync(id, orgId);

        if (!result)
            return NotFound(new { message = "Tarifa no encontrada." });

        return Ok(new { message = "Tarifa eliminada." });
    }
}
