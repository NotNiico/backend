namespace Api.Controllers;

using System.Security.Claims;
using Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Interfaces;
using Application.Scheduling;
using Application.Time;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CheckinsController : ControllerBase
{
    private readonly ICheckinRepository _checkinRepo;
    private readonly IReservationRepository _reservationRepo;
    private readonly TimeProvider _clock;

    public CheckinsController(
        ICheckinRepository checkinRepo,
        IReservationRepository reservationRepo,
        TimeProvider clock)
    {
        _checkinRepo = checkinRepo;
        _reservationRepo = reservationRepo;
        _clock = clock;
    }

    private int GetOrganizationId() => User.GetOrganizationId();

    private int GetUserId() =>
        int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    private bool IsAdmin() => User.IsInRole("Administrador");

    [HttpGet("reservation/{reservationId}")]
    public async Task<IActionResult> GetByReservation(int reservationId)
    {
        var orgId = GetOrganizationId();

        var reservation = await _reservationRepo.GetByIdAsync(reservationId, orgId);
        if (reservation == null)
            return NotFound(new { message = "Reserva no encontrada." });

        if (!IsAdmin() && reservation.UserId != GetUserId())
            return Forbid();

        var checkin = await _checkinRepo.GetByReservationIdAsync(reservationId, orgId);
        if (checkin == null)
            return NotFound(new { message = "No hay check-in para esta reserva." });

        return Ok(new CheckinDto
        {
            Id = checkin.Id,
            ReservationId = checkin.ReservationId,
            QrToken = checkin.QrToken,
            CheckedInAt = checkin.CheckedInAt,
            CreatedAt = checkin.CreatedAt
        });
    }

    [HttpPost]
    public async Task<IActionResult> CheckIn([FromBody] CheckinRequestDto dto)
    {
        var orgId = GetOrganizationId();

        if (string.IsNullOrWhiteSpace(dto.QrToken))
            return BadRequest(new { message = "Falta el código de check-in." });

        var checkin = await _checkinRepo.GetByQrTokenAsync(dto.QrToken, orgId);
        if (checkin == null)
            return NotFound(new { message = "Código de check-in inválido." });

        if (checkin.CheckedInAt != null)
            return Conflict(new { message = "El check-in ya fue realizado.", checkedInAt = checkin.CheckedInAt });

        var reservation = await _reservationRepo.GetByIdAsync(checkin.ReservationId, orgId);
        if (reservation != null && reservation.UserId != GetUserId())
            return Forbid();

        if (reservation == null || reservation.Status != "Confirmed")
            return BadRequest(new { message = "La reserva no está confirmada." });

        var outsideWindow = ReservationWindow.ValidateCheckin(reservation.StartTime, reservation.EndTime, _clock.UtcNow());
        if (outsideWindow != null)
            return BadRequest(new { message = outsideWindow });

        var ok = await _checkinRepo.MarkCheckedInAsync(checkin.Id);
        if (!ok)
            return Conflict(new { message = "No se pudo registrar el check-in." });

        return Ok(new { message = "Check-in registrado.", reservationId = checkin.ReservationId });
    }
}
