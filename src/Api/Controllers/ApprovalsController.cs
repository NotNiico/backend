namespace Api.Controllers;

using System.Security.Claims;
using Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Interfaces;
using Application.Time;
using Domain.Entities;
using Domain.Enums;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Administrador")]
public class ApprovalsController : ControllerBase
{
    private readonly IApprovalRepository _approvalRepo;
    private readonly IReservationRepository _reservationRepo;
    private readonly ICheckinRepository _checkinRepo;
    private readonly IOrganizationRepository _orgRepo;
    private readonly ICoworkingBookingService _coworking;
    private readonly ISubscriptionService _subscriptions;
    private readonly TimeProvider _clock;

    public ApprovalsController(
        IApprovalRepository approvalRepo,
        IReservationRepository reservationRepo,
        ICheckinRepository checkinRepo,
        IOrganizationRepository orgRepo,
        ICoworkingBookingService coworking,
        ISubscriptionService subscriptions,
        TimeProvider clock)
    {
        _approvalRepo = approvalRepo;
        _reservationRepo = reservationRepo;
        _checkinRepo = checkinRepo;
        _orgRepo = orgRepo;
        _coworking = coworking;
        _subscriptions = subscriptions;
        _clock = clock;
    }

    private static bool IsCoworking(Approval approval) => approval.Reservation?.Payment is not null;

    private int GetOrganizationId() => User.GetOrganizationId();

    private int GetUserId() =>
        int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    private bool HasStarted(Approval approval) =>
        approval.Reservation != null && approval.Reservation.StartTime <= _clock.UtcNow();

    private static ApprovalDto ToDto(Approval a) => new()
    {
        Id = a.Id,
        ReservationId = a.ReservationId,
        ApproverId = a.ApproverId,
        ApproverName = a.Approver?.FullName,
        Status = a.Status,
        Comments = a.Comments,
        DecidedAt = a.DecidedAt,
        CreatedAt = a.CreatedAt,
        RequesterName = a.Reservation?.User?.FullName,
        RequesterEmail = a.Reservation?.User?.Email,
        IsCoworking = IsCoworking(a),
        Payment = a.Reservation?.Payment is { } payment ? ReservationPaymentDto.From(payment) : null,
        ReservationType = a.Reservation?.Type ?? default,
        TargetName = a.Reservation?.TargetName,
        StartTime = a.Reservation?.StartTime ?? default,
        EndTime = a.Reservation?.EndTime ?? default,
        Quantity = a.Reservation?.Quantity
    };

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status,
        [FromQuery] string? search,
        [FromQuery] ReservationOrigin? origin,
        [FromQuery] ReservationSortField? sortBy,
        [FromQuery] SortDirection? sortDir,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 20;

        var orgId = GetOrganizationId();
        var sort = await ReservationSortQuery.BuildAsync(sortBy, sortDir, orgId, _orgRepo, _clock);
        var result = await _approvalRepo.GetAllByOrganizationAsync(orgId, status, search, origin, page, pageSize, sort);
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
        var approval = await _approvalRepo.GetByIdAsync(id, orgId);

        if (approval == null)
            return NotFound(new { message = "Aprobación no encontrada." });

        return Ok(ToDto(approval));
    }

    [HttpPost("{id}/approve")]
    public async Task<IActionResult> Approve(int id, [FromBody] DecideApprovalDto dto)
    {
        var orgId = GetOrganizationId();
        var approverId = GetUserId();

        var approval = await _approvalRepo.GetByIdAsync(id, orgId);
        if (approval == null)
            return NotFound(new { message = "Aprobación no encontrada." });

        if (approval.Status == "Cancelled" || approval.Reservation?.Status == "Cancelled")
            return BadRequest(new { message = "La reserva ya no está pendiente: el solicitante la canceló." });

        if (approval.Status != "Pending")
            return BadRequest(new { message = "La solicitud ya fue resuelta." });

        if (HasStarted(approval))
            return BadRequest(new { message = "La reserva ya empezó; la solicitud venció." });

        if (approval.Reservation?.Status != "Pending")
            return BadRequest(new { message = "La reserva ya no está pendiente: el solicitante la canceló." });

        if (IsCoworking(approval))
        {
            await _coworking.ApproveAsync(approval, approverId, dto.Comments);
            return Ok(new { message = "Reserva aprobada." });
        }

        await _approvalRepo.DecideAsync(id, approverId, "Approved", dto.Comments);
        await _reservationRepo.UpdateStatusAsync(approval.ReservationId, "Confirmed", orgId);

        // El código de check-in solo se genera si la organización tiene el check-in habilitado.
        if ((await _subscriptions.GetAccessAsync(orgId)).CheckinEnabled)
        {
            var existingCheckin = await _checkinRepo.GetByReservationIdAsync(approval.ReservationId, orgId);
            if (existingCheckin == null)
            {
                await _checkinRepo.CreateAsync(new Checkin
                {
                    OrganizationId = orgId,
                    ReservationId = approval.ReservationId,
                    Code = Guid.NewGuid().ToString("N")
                });
            }
        }

        return Ok(new { message = "Reserva aprobada." });
    }

    [HttpPost("{id}/reject")]
    public async Task<IActionResult> Reject(int id, [FromBody] DecideApprovalDto dto)
    {
        var orgId = GetOrganizationId();
        var approverId = GetUserId();

        var approval = await _approvalRepo.GetByIdAsync(id, orgId);
        if (approval == null)
            return NotFound(new { message = "Aprobación no encontrada." });

        if (approval.Status == "Cancelled" || approval.Reservation?.Status == "Cancelled")
            return BadRequest(new { message = "La reserva ya no está pendiente: el solicitante la canceló." });

        if (approval.Status != "Pending")
            return BadRequest(new { message = "La solicitud ya fue resuelta." });

        if (HasStarted(approval))
            return BadRequest(new { message = "La reserva ya empezó; la solicitud venció." });

        if (approval.Reservation?.Status != "Pending")
            return BadRequest(new { message = "La reserva ya no está pendiente: el solicitante la canceló." });

        if (IsCoworking(approval))
        {
            await _coworking.RejectAsync(approval, approverId, dto.Comments);
            return Ok(new { message = "Reserva rechazada." });
        }

        await _approvalRepo.DecideAsync(id, approverId, "Rejected", dto.Comments);
        await _reservationRepo.UpdateStatusAsync(approval.ReservationId, "Rejected", orgId);

        return Ok(new { message = "Reserva rechazada." });
    }
}
