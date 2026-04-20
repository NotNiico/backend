namespace Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ReservationsController : ControllerBase
{
    private readonly IReservationRepository _reservationRepo;
    private readonly ISpaceRepository _spaceRepo;

    public ReservationsController(
        IReservationRepository reservationRepo,
        ISpaceRepository spaceRepo)
    {
        _reservationRepo = reservationRepo;
        _spaceRepo = spaceRepo;
    }

    private int GetOrganizationId() =>
        int.Parse(User.FindFirst("OrganizationId")!.Value);

    private int GetUserId() =>
        int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    private bool IsAdmin() => User.IsInRole("Administrador");

    private async Task<ReservationDto> ToDtoAsync(Reservation r)
    {
        var resources = await _reservationRepo.GetResourcesAsync(r.Id);

        return new ReservationDto
        {
            Id = r.Id,
            UserId = r.UserId,
            UserFullName = r.User?.FullName,
            SpaceId = r.SpaceId,
            SpaceName = r.Space?.Name,
            StartTime = r.StartTime,
            EndTime = r.EndTime,
            Purpose = r.Purpose,
            Status = r.Status,
            CreatedAt = r.CreatedAt,
            Resources = resources.Select(rr => new ReservationResourceDto
            {
                ResourceId = rr.ResourceId,
                ResourceName = rr.Resource?.Name,
                Quantity = rr.Quantity
            }).ToList()
        };
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var orgId = GetOrganizationId();
        var userId = GetUserId();

        var reservations = IsAdmin()
            ? await _reservationRepo.GetAllByOrganizationAsync(orgId)
            : await _reservationRepo.GetAllByUserAsync(userId);

        var result = new List<ReservationDto>();
        foreach (var r in reservations)
            result.Add(await ToDtoAsync(r));

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var orgId = GetOrganizationId();
        var reservation = await _reservationRepo.GetByIdAsync(id, orgId);

        if (reservation == null)
            return NotFound(new { message = "Reserva no encontrada." });

        if (!IsAdmin() && reservation.UserId != GetUserId())
            return Forbid();

        return Ok(await ToDtoAsync(reservation));
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReservationDto dto)
    {
        var orgId = GetOrganizationId();
        var userId = GetUserId();

        if (dto.StartTime >= dto.EndTime)
            return BadRequest(new { message = "La hora de inicio debe ser anterior a la de fin." });

        if (dto.SpaceId == null && (dto.Resources == null || dto.Resources.Count == 0))
            return BadRequest(new { message = "Debe especificar un espacio o al menos un recurso." });

        if (dto.SpaceId.HasValue)
        {
            var space = await _spaceRepo.GetByIdAsync(dto.SpaceId.Value, orgId);
            if (space == null)
                return BadRequest(new { message = "Espacio no encontrado." });

            var overlap = await _reservationRepo.HasOverlapAsync(dto.SpaceId.Value, dto.StartTime, dto.EndTime);
            if (overlap)
                return Conflict(new { message = "El espacio ya está reservado en ese horario." });
        }

        var reservation = new Reservation
        {
            UserId = userId,
            SpaceId = dto.SpaceId,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Purpose = dto.Purpose,
            Status = "Pending"
        };

        var resources = (dto.Resources ?? new List<CreateReservationResourceDto>())
            .Select(r => new ReservationResource
            {
                ResourceId = r.ResourceId,
                Quantity = r.Quantity
            });

        var id = await _reservationRepo.CreateAsync(reservation, resources);
        var created = await _reservationRepo.GetByIdAsync(id, orgId);

        return CreatedAtAction(nameof(GetById), new { id }, await ToDtoAsync(created!));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Cancel(int id)
    {
        var orgId = GetOrganizationId();
        var reservation = await _reservationRepo.GetByIdAsync(id, orgId);

        if (reservation == null)
            return NotFound(new { message = "Reserva no encontrada." });

        if (!IsAdmin() && reservation.UserId != GetUserId())
            return Forbid();

        await _reservationRepo.DeleteAsync(id, orgId);
        return Ok(new { message = "Reserva cancelada." });
    }
}
