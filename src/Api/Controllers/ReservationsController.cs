namespace Api.Controllers;

using System.Security.Claims;
using Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Interfaces;
using Application.Scheduling;
using Application.Time;
using Domain.Entities;
using Domain.Enums;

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
    private readonly IOrganizationRepository _orgRepo;
    private readonly ICoworkingBookingService _coworking;
    private readonly TimeProvider _clock;

    public ReservationsController(
        IReservationRepository reservationRepo,
        ISpaceRepository spaceRepo,
        IResourceRepository resourceRepo,
        IApprovalRepository approvalRepo,
        ICheckinRepository checkinRepo,
        IOrganizationRepository orgRepo,
        ICoworkingBookingService coworking,
        TimeProvider clock)
    {
        _reservationRepo = reservationRepo;
        _spaceRepo = spaceRepo;
        _resourceRepo = resourceRepo;
        _approvalRepo = approvalRepo;
        _checkinRepo = checkinRepo;
        _orgRepo = orgRepo;
        _coworking = coworking;
        _clock = clock;
    }

    private int GetOrganizationId() => User.GetOrganizationId();

    private int GetUserId() =>
        int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    private bool IsAdmin() => User.IsInRole("Administrador");

    private static ReservationWithPaymentDto ToDto(Reservation r) => new()
    {
        Id = r.Id,
        UserId = r.UserId,
        UserFullName = r.User?.FullName,
        UserEmail = r.User?.Email,
        IsCoworking = r.Payment is not null,
        Payment = r.Payment is null ? null : ReservationPaymentDto.From(r.Payment),
        Type = r.Type,
        TargetId = r.TargetId,
        TargetName = r.TargetName,
        Quantity = r.Quantity,
        StartTime = r.StartTime,
        EndTime = r.EndTime,
        Purpose = r.Purpose,
        Status = r.Status,
        CreatedAt = r.CreatedAt,
        HasCheckin = r.HasCheckin,
        ApprovalComments = r.Approval?.Comments,
        ApprovalDecidedAt = r.Approval?.DecidedAt,
        ApproverName = r.Approval?.Approver?.FullName
    };

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] ReservationType? type,
        [FromQuery] string? search,
        [FromQuery] ReservationListType? listType,
        [FromQuery] ReservationOrigin? origin,
        [FromQuery] ReservationSortField? sortBy,
        [FromQuery] SortDirection? sortDir,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 20;

        var orgId = GetOrganizationId();
        int? userId = IsAdmin() ? null : GetUserId();

        var statuses = status?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var sort = await ReservationSortQuery.BuildAsync(sortBy, sortDir, orgId, _orgRepo, _clock);

        var result = await _reservationRepo.GetFilteredAsync(
            orgId, userId, statuses, from, to, type, search, listType, origin, _clock.UtcNow(), page, pageSize, sort);
        return Ok(new
        {
            result.Page,
            result.PageSize,
            result.TotalCount,
            result.TotalPages,
            Items = result.Items.Select(ToDto)
        });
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

        if (dto.StartTime < _clock.UtcNow())
            return BadRequest(new { message = "No se puede reservar en el pasado." });

        var duration = dto.EndTime - dto.StartTime;
        if (duration.TotalMinutes < 15)
            return BadRequest(new { message = "La duración mínima de una reserva es 15 minutos." });

        if ((dto.StartTime - _clock.UtcNow()).TotalDays > 90)
            return BadRequest(new { message = "No se puede reservar con más de 90 días de anticipación." });

        var org = await _orgRepo.GetByIdAsync(orgId);

        bool requiresApproval;

        if (dto.Type == ReservationType.Space)
        {
            if (dto.Quantity != null)
                return BadRequest(new { message = "Las reservas de espacio no llevan cantidad." });

            var space = await _spaceRepo.GetByIdAsync(dto.TargetId, orgId);
            if (space == null)
                return BadRequest(new { message = "Espacio no encontrado." });

            var zone = AppTimeZone.Resolve(org?.TimeZoneId);

            var outsideHours = BusinessHoursPolicy.Validate(
                space.BusinessHours,
                space.MinDurationMinutes,
                space.MaxDurationMinutes,
                AppTimeZone.ToLocal(dto.StartTime, zone),
                AppTimeZone.ToLocal(dto.EndTime, zone));

            if (outsideHours != null)
                return BadRequest(new { message = outsideHours });

            if (await _reservationRepo.HasSpaceOverlapAsync(dto.TargetId, dto.StartTime, dto.EndTime))
                return Conflict(new { message = "El espacio ya está reservado en ese horario." });

            requiresApproval = space.RequiresApproval;
        }
        else if (dto.Type == ReservationType.Resource)
        {
            if (User.IsInRole("EmpleadoExterno"))
                return BadRequest(new { message = "Los usuarios externos solo pueden reservar espacios." });

            // Los recursos pueden reservarse por períodos prolongados (días, meses).
            if (duration.TotalDays > 365)
                return BadRequest(new { message = "La duración máxima de una reserva de recurso es 365 días." });

            if (dto.Quantity == null || dto.Quantity <= 0)
                return BadRequest(new { message = "La cantidad debe ser mayor a cero." });

            var resource = await _resourceRepo.GetByIdAsync(dto.TargetId, orgId);
            if (resource == null)
                return BadRequest(new { message = "Recurso no encontrado." });

            var zone = AppTimeZone.Resolve(org?.TimeZoneId);
            var localStart = AppTimeZone.ToLocal(dto.StartTime, zone);
            var localEnd = AppTimeZone.ToLocal(dto.EndTime, zone);

            var outsideHours = resource.BookingMode == BookingMode.Daily
                ? BusinessHoursPolicy.ValidateDaily(
                    resource.BusinessHours,
                    resource.MinDurationDays,
                    resource.MaxDurationDays,
                    localStart,
                    localEnd)
                : BusinessHoursPolicy.Validate(
                    resource.BusinessHours,
                    resource.MinDurationMinutes,
                    resource.MaxDurationMinutes,
                    localStart,
                    localEnd,
                    BusinessHoursPolicy.ResourceSubject);

            if (outsideHours != null)
                return BadRequest(new { message = outsideHours });

            if (dto.Quantity > resource.Quantity)
                return BadRequest(new { message = $"Cantidad solicitada excede el total de {resource.Name}." });

            var alreadyReserved = await _reservationRepo.GetPeakReservedQuantityAsync(
                dto.TargetId, dto.StartTime, dto.EndTime);

            if (alreadyReserved + dto.Quantity.Value > resource.Quantity)
            {
                var available = resource.Quantity - alreadyReserved;
                return Conflict(new
                {
                    message = $"No hay suficiente stock de {resource.Name} en ese horario. Disponible: {available}."
                });
            }

            requiresApproval = resource.RequiresApproval;
        }
        else
        {
            return BadRequest(new { message = "Tipo de reserva inválido." });
        }

        var reservation = new Reservation
        {
            OrganizationId = orgId,
            UserId = userId,
            Type = dto.Type,
            TargetId = dto.TargetId,
            Quantity = dto.Type == ReservationType.Resource ? dto.Quantity : null,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Purpose = dto.Purpose,
            Status = requiresApproval ? "Pending" : "Confirmed"
        };

        var id = await _reservationRepo.CreateAsync(reservation);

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
            // El QR de check-in solo se genera si la organización tiene el check-in habilitado.
            if (org?.CheckinEnabled == true)
            {
                await _checkinRepo.CreateAsync(new Checkin
                {
                    OrganizationId = orgId,
                    ReservationId = id,
                    QrToken = Guid.NewGuid().ToString("N")
                });
            }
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

        if (reservation.EndTime <= _clock.UtcNow())
            return BadRequest(new { message = "No se puede cancelar una reserva que ya terminó." });

        if (reservation.Status is "Cancelled" or "Rejected" or "Expired")
            return BadRequest(new { message = "La reserva ya está cancelada, rechazada o vencida." });

        if (reservation.Payment is not null)
        {
            try
            {
                var outcome = await _coworking.CancelByOrganizationAsync(reservation);
                return Ok(new { message = "Reserva cancelada.", refunded = outcome.Refunded, refundedAmount = outcome.RefundedAmount });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        await _reservationRepo.DeleteAsync(id, orgId);
        return Ok(new { message = "Reserva cancelada." });
    }
}
