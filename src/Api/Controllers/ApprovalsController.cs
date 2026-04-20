namespace Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Administrador")]
public class ApprovalsController : ControllerBase
{
    private readonly IApprovalRepository _approvalRepo;
    private readonly IReservationRepository _reservationRepo;
    private readonly ICheckinRepository _checkinRepo;

    public ApprovalsController(
        IApprovalRepository approvalRepo,
        IReservationRepository reservationRepo,
        ICheckinRepository checkinRepo)
    {
        _approvalRepo = approvalRepo;
        _reservationRepo = reservationRepo;
        _checkinRepo = checkinRepo;
    }

    private int GetOrganizationId() =>
        int.Parse(User.FindFirst("OrganizationId")!.Value);

    private int GetUserId() =>
        int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    private static ApprovalDto ToDto(Approval a) => new()
    {
        Id = a.Id,
        ReservationId = a.ReservationId,
        ApproverId = a.ApproverId,
        ApproverName = a.Approver?.FullName,
        Status = a.Status,
        Comments = a.Comments,
        DecidedAt = a.DecidedAt,
        CreatedAt = a.CreatedAt
    };

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status)
    {
        var orgId = GetOrganizationId();
        var approvals = await _approvalRepo.GetAllByOrganizationAsync(orgId, status);
        return Ok(approvals.Select(ToDto));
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

    [HttpPost("reservation/{reservationId}")]
    public async Task<IActionResult> CreateForReservation(int reservationId)
    {
        var orgId = GetOrganizationId();
        var reservation = await _reservationRepo.GetByIdAsync(reservationId, orgId);

        if (reservation == null)
            return NotFound(new { message = "Reserva no encontrada." });

        var existing = await _approvalRepo.GetByReservationIdAsync(reservationId, orgId);
        if (existing != null)
            return Conflict(new { message = "La reserva ya tiene una solicitud de aprobación." });

        var approval = new Approval
        {
            ReservationId = reservationId,
            Status = "Pending"
        };

        var id = await _approvalRepo.CreateAsync(approval);
        var created = await _approvalRepo.GetByIdAsync(id, orgId);

        return CreatedAtAction(nameof(GetById), new { id }, ToDto(created!));
    }

    [HttpPost("{id}/approve")]
    public async Task<IActionResult> Approve(int id, [FromBody] DecideApprovalDto dto)
    {
        var orgId = GetOrganizationId();
        var approverId = GetUserId();

        var approval = await _approvalRepo.GetByIdAsync(id, orgId);
        if (approval == null)
            return NotFound(new { message = "Aprobación no encontrada." });

        if (approval.Status != "Pending")
            return BadRequest(new { message = "La solicitud ya fue resuelta." });

        await _approvalRepo.DecideAsync(id, approverId, "Approved", dto.Comments);
        await _reservationRepo.UpdateStatusAsync(approval.ReservationId, "Confirmed");

        var existingCheckin = await _checkinRepo.GetByReservationIdAsync(approval.ReservationId, orgId);
        if (existingCheckin == null)
        {
            await _checkinRepo.CreateAsync(new Checkin
            {
                ReservationId = approval.ReservationId,
                QrToken = Guid.NewGuid().ToString("N")
            });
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

        if (approval.Status != "Pending")
            return BadRequest(new { message = "La solicitud ya fue resuelta." });

        await _approvalRepo.DecideAsync(id, approverId, "Rejected", dto.Comments);
        await _reservationRepo.UpdateStatusAsync(approval.ReservationId, "Rejected");

        return Ok(new { message = "Reserva rechazada." });
    }
}
