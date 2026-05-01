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
    private readonly IResourceRepository _resourceRepo;
    private readonly IApprovalRepository _approvalRepo;
    private readonly ICheckinRepository _checkinRepo;

    public ReservationsController(
        IReservationRepository reservationRepo,
        ISpaceRepository spaceRepo,
        IResourceRepository resourceRepo,
        IApprovalRepository approvalRepo,
        ICheckinRepository checkinRepo)
    {
        _reservationRepo = reservationRepo;
        _spaceRepo = spaceRepo;
        _resourceRepo = resourceRepo;
        _approvalRepo = approvalRepo;
        _checkinRepo = checkinRepo;
    }

    private int GetOrganizationId() =>
        int.Parse(User.FindFirst("OrganizationId")!.Value);

    private int GetUserId() =>
        int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    private bool IsAdmin() => User.IsInRole("Administrador");

    private static ReservationDto ToDto(Reservation r) => new()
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
        Resources = r.ReservationResources.Select(rr => new ReservationResourceDto
        {
            ResourceId = rr.ResourceId,
            ResourceName = rr.Resource?.Name,
            Quantity = rr.Quantity
        }).ToList()
    };

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var orgId = GetOrganizationId();

        var reservations = IsAdmin()
            ? await _reservationRepo.GetAllByOrganizationAsync(orgId)
            : await _reservationRepo.GetAllByUserAsync(GetUserId(), orgId);

        return Ok(reservations.Select(ToDto));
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

        return Ok(ToDto(reservation));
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

        bool requiresApproval = false;

        if (dto.SpaceId.HasValue)
        {
            var space = await _spaceRepo.GetByIdAsync(dto.SpaceId.Value, orgId);
            if (space == null)
                return BadRequest(new { message = "Espacio no encontrado." });

            if (await _reservationRepo.HasOverlapAsync(dto.SpaceId.Value, dto.StartTime, dto.EndTime))
                return Conflict(new { message = "El espacio ya está reservado en ese horario." });

            if (space.RequiresApproval)
                requiresApproval = true;
        }

        var resources = new List<ReservationResource>();
        foreach (var r in dto.Resources ?? new List<CreateReservationResourceDto>())
        {
            var resource = await _resourceRepo.GetByIdAsync(r.ResourceId, orgId);
            if (resource == null)
                return BadRequest(new { message = $"Recurso {r.ResourceId} no encontrado." });

            if (r.Quantity <= 0)
                return BadRequest(new { message = "La cantidad debe ser mayor a cero." });

            if (r.Quantity > resource.Quantity)
                return BadRequest(new { message = $"Cantidad solicitada excede lo disponible para {resource.Name}." });

            if (resource.RequiresApproval)
                requiresApproval = true;

            resources.Add(new ReservationResource
            {
                ResourceId = r.ResourceId,
                Quantity = r.Quantity
            });
        }

        var reservation = new Reservation
        {
            OrganizationId = orgId,
            UserId = userId,
            SpaceId = dto.SpaceId,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Purpose = dto.Purpose,
            Status = requiresApproval ? "Pending" : "Confirmed"
        };

        var id = await _reservationRepo.CreateAsync(reservation, resources);

        if (requiresApproval)
        {
            await _approvalRepo.CreateAsync(new Approval
            {
                OrganizationId = orgId,
                ReservationId = id,
                Status = "Pending"
            });
        }
        else
        {
            await _checkinRepo.CreateAsync(new Checkin
            {
                OrganizationId = orgId,
                ReservationId = id,
                QrToken = Guid.NewGuid().ToString("N")
            });
        }

        var created = await _reservationRepo.GetByIdAsync(id, orgId);
        return CreatedAtAction(nameof(GetById), new { id }, ToDto(created!));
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
