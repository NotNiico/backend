namespace Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;
using Domain.Enums;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SpacesController : ControllerBase
{
    private readonly ISpaceRepository _spaceRepo;
    private readonly IReservationRepository _reservationRepo;

    public SpacesController(ISpaceRepository spaceRepo, IReservationRepository reservationRepo)
    {
        _spaceRepo = spaceRepo;
        _reservationRepo = reservationRepo;
    }

    private int GetOrganizationId()
    {
        return int.Parse(User.FindFirst("OrganizationId")!.Value);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var orgId = GetOrganizationId();
        var spaces = await _spaceRepo.GetAllAsync(orgId);

        var result = spaces.Select(s => new SpaceDto
        {
            Id = s.Id,
            Name = s.Name,
            Description = s.Description,
            Capacity = s.Capacity,
            Type = s.Type,
            HasProjector = s.HasProjector,
            HasSound = s.HasSound,
            IsCoworking = s.IsCoworking,
            RequiresApproval = s.RequiresApproval,
            IsActive = s.IsActive,
            CreatedAt = s.CreatedAt
        });

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var orgId = GetOrganizationId();
        var space = await _spaceRepo.GetByIdAsync(id, orgId);

        if (space == null)
            return NotFound(new { message = "Espacio no encontrado." });

        return Ok(new SpaceDto
        {
            Id = space.Id,
            Name = space.Name,
            Description = space.Description,
            Capacity = space.Capacity,
            Type = space.Type,
            HasProjector = space.HasProjector,
            HasSound = space.HasSound,
            IsCoworking = space.IsCoworking,
            RequiresApproval = space.RequiresApproval,
            IsActive = space.IsActive,
            CreatedAt = space.CreatedAt
        });
    }

    [HttpPost]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Create([FromBody] CreateSpaceDto dto)
    {
        var orgId = GetOrganizationId();

        var space = new Space
        {
            OrganizationId = orgId,
            Name = dto.Name,
            Description = dto.Description,
            Capacity = dto.Capacity,
            Type = dto.Type,
            HasProjector = dto.HasProjector,
            HasSound = dto.HasSound,
            IsCoworking = dto.IsCoworking,
            RequiresApproval = dto.RequiresApproval
        };

        var id = await _spaceRepo.CreateAsync(space);
        var created = await _spaceRepo.GetByIdAsync(id, orgId);

        return CreatedAtAction(nameof(GetById), new { id }, new SpaceDto
        {
            Id = created!.Id,
            Name = created.Name,
            Description = created.Description,
            Capacity = created.Capacity,
            Type = created.Type,
            HasProjector = created.HasProjector,
            HasSound = created.HasSound,
            IsCoworking = created.IsCoworking,
            RequiresApproval = created.RequiresApproval,
            IsActive = created.IsActive,
            CreatedAt = created.CreatedAt
        });
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSpaceDto dto)
    {
        var orgId = GetOrganizationId();
        var existing = await _spaceRepo.GetByIdAsync(id, orgId);

        if (existing == null)
            return NotFound(new { message = "Espacio no encontrado." });

        existing.Name = dto.Name;
        existing.Description = dto.Description;
        existing.Capacity = dto.Capacity;
        existing.Type = dto.Type;
        existing.HasProjector = dto.HasProjector;
        existing.HasSound = dto.HasSound;
        existing.IsCoworking = dto.IsCoworking;
        existing.RequiresApproval = dto.RequiresApproval;
        existing.IsActive = dto.IsActive;

        await _spaceRepo.UpdateAsync(existing);
        return Ok(new { message = "Espacio actualizado." });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Delete(int id)
    {
        var orgId = GetOrganizationId();
        var result = await _spaceRepo.DeleteAsync(id, orgId);

        if (!result)
            return NotFound(new { message = "Espacio no encontrado." });

        return Ok(new { message = "Espacio eliminado." });
    }

    [HttpGet("{id}/availability")]
    public async Task<IActionResult> GetAvailability(int id, [FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        var orgId = GetOrganizationId();

        if (from >= to)
            return BadRequest(new { message = "El parámetro 'from' debe ser anterior a 'to'." });

        if ((to - from).TotalDays > 90)
            return BadRequest(new { message = "El rango máximo permitido es de 90 días." });

        var space = await _spaceRepo.GetByIdAsync(id, orgId);
        if (space == null)
            return NotFound(new { message = "Espacio no encontrado." });

        var reservations = await _reservationRepo.GetActiveByTargetInRangeAsync(
            ReservationType.Space, id, from, to, orgId);

        return Ok(new SpaceAvailabilityDto
        {
            SpaceId = id,
            From = from,
            To = to,
            BusySlots = reservations.Select(r => new BusySlotDto
            {
                ReservationId = r.Id,
                StartTime = r.StartTime,
                EndTime = r.EndTime,
                Status = r.Status,
                Quantity = null
            }).ToList()
        });
    }
}