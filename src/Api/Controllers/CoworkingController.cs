namespace Api.Controllers;

using System.Security.Claims;
using Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Application.DTOs;
using Application.DTOs.Coworking;
using Application.Interfaces;
using Application.Pricing;
using Application.Scheduling;
using Application.Time;
using Domain.Entities;
using Domain.Enums;

[ApiController]
[Route("api/coworking")]
[Authorize]
public class CoworkingController : ControllerBase
{
    public const string PublicCatalogPolicy = "public-catalog";

    private readonly ISpaceRepository _spaceRepo;
    private readonly IReservationRepository _reservationRepo;
    private readonly IApprovalRepository _approvalRepo;
    private readonly ICheckinRepository _checkinRepo;
    private readonly IOrganizationRepository _orgRepo;
    private readonly IFileStorage _storage;
    private readonly TimeProvider _clock;

    public CoworkingController(
        ISpaceRepository spaceRepo,
        IReservationRepository reservationRepo,
        IApprovalRepository approvalRepo,
        ICheckinRepository checkinRepo,
        IOrganizationRepository orgRepo,
        IFileStorage storage,
        TimeProvider clock)
    {
        _spaceRepo = spaceRepo;
        _reservationRepo = reservationRepo;
        _approvalRepo = approvalRepo;
        _checkinRepo = checkinRepo;
        _orgRepo = orgRepo;
        _storage = storage;
        _clock = clock;
    }

    private int GetUserId() =>
        int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    private CoworkingSpaceDto ToSpaceDto(Space s)
    {
        var rate = s.Rate!;

        return new CoworkingSpaceDto
        {
            Id = s.Id,
            OrganizationId = s.OrganizationId,
            OrganizationName = s.OrganizationName ?? string.Empty,
            Name = s.Name,
            Description = s.Description,
            Capacity = s.Capacity,
            Type = s.Type,
            HasProjector = s.HasProjector,
            HasSound = s.HasSound,
            RequiresApproval = s.RequiresApproval,
            MinDurationMinutes = s.MinDurationMinutes,
            MaxDurationMinutes = s.MaxDurationMinutes,
            HourlyPrice = rate.HourlyPrice,
            DailyPrice = rate.DailyPrice,
            Currency = rate.Currency,
            BusinessHours = s.BusinessHours.Select(BusinessHoursPolicy.ToDto).ToList(),
            Images = s.Images
                .Select(i => new SpaceImageDto
                {
                    Id = i.Id,
                    Url = Request.ToAbsoluteUrl(i.Url)!,
                    ThumbnailUrl = Request.ToAbsoluteUrl(_storage.ThumbnailUrlFor(i.Url))!,
                    SortOrder = i.SortOrder
                })
                .ToList()
        };
    }

    private static ReservationDto ToReservationDto(Reservation r) => new()
    {
        Id = r.Id,
        UserId = r.UserId,
        UserFullName = r.User?.FullName,
        Type = r.Type,
        TargetId = r.TargetId,
        TargetName = r.TargetName,
        Quantity = r.Quantity,
        StartTime = r.StartTime,
        EndTime = r.EndTime,
        Purpose = r.Purpose,
        Status = r.Status,
        CreatedAt = r.CreatedAt,
        ApprovalComments = r.Approval?.Comments,
        ApprovalDecidedAt = r.Approval?.DecidedAt,
        ApproverName = r.Approval?.Approver?.FullName
    };

    [HttpGet("spaces")]
    [AllowAnonymous]
    [EnableRateLimiting(PublicCatalogPolicy)]
    public async Task<IActionResult> GetSpaces()
    {
        var spaces = await _spaceRepo.GetAllCoworkingPublicAsync();
        return Ok(spaces.Select(ToSpaceDto));
    }

    [HttpGet("spaces/{id}")]
    [AllowAnonymous]
    [EnableRateLimiting(PublicCatalogPolicy)]
    public async Task<IActionResult> GetSpace(int id)
    {
        var space = await _spaceRepo.GetPublicCoworkingByIdAsync(id);
        if (space == null)
            return NotFound(new { message = "Espacio no encontrado." });

        return Ok(ToSpaceDto(space));
    }

    [HttpGet("spaces/{id}/availability")]
    [AllowAnonymous]
    [EnableRateLimiting(PublicCatalogPolicy)]
    public async Task<IActionResult> GetAvailability(int id, [FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        if (from >= to)
            return BadRequest(new { message = "El parámetro 'from' debe ser anterior a 'to'." });

        if ((to - from).TotalDays > 90)
            return BadRequest(new { message = "El rango máximo permitido es de 90 días." });

        var space = await _spaceRepo.GetPublicCoworkingByIdAsync(id);
        if (space == null)
            return NotFound(new { message = "Espacio no encontrado." });

        var reservations = await _reservationRepo.GetActiveByTargetInRangeAsync(
            ReservationType.Space, id, from, to, space.OrganizationId);

        return Ok(new
        {
            SpaceId = id,
            From = from,
            To = to,
            BusySlots = reservations.Select(r => new { r.StartTime, r.EndTime }).ToList()
        });
    }

    [HttpGet("spaces/{id}/quote")]
    [AllowAnonymous]
    [EnableRateLimiting(PublicCatalogPolicy)]
    public async Task<IActionResult> GetQuote(int id, [FromQuery] DateTime start, [FromQuery] DateTime end)
    {
        if (start >= end)
            return BadRequest(new { message = "El parámetro 'start' debe ser anterior a 'end'." });

        var space = await _spaceRepo.GetPublicCoworkingByIdAsync(id);
        if (space == null)
            return NotFound(new { message = "Espacio no encontrado." });

        var org = await _orgRepo.GetByIdAsync(space.OrganizationId);
        var zone = AppTimeZone.Resolve(org?.TimeZoneId);
        var localStart = AppTimeZone.ToLocal(start, zone);
        var localEnd = AppTimeZone.ToLocal(end, zone);

        var outsideHours = BusinessHoursPolicy.Validate(
            space.BusinessHours, space.MinDurationMinutes, space.MaxDurationMinutes, localStart, localEnd);

        if (outsideHours != null)
            return BadRequest(new { message = outsideHours });

        var quote = CoworkingPricing.Quote(space.Rate!, space.BusinessHours, localStart, localEnd);
        return Ok(QuoteDto.From(id, start, end, quote));
    }

    [HttpGet("reservations")]
    public async Task<IActionResult> GetMyReservations()
    {
        var reservations = await _reservationRepo.GetAllByUserIdAsync(GetUserId());
        return Ok(reservations.Select(ToReservationDto));
    }

    [HttpPost("reservations")]
    public async Task<IActionResult> CreateReservation([FromBody] CreateCoworkingReservationDto dto)
    {
        if (dto.StartTime >= dto.EndTime)
            return BadRequest(new { message = "La hora de inicio debe ser anterior a la de fin." });

        if (dto.StartTime < _clock.UtcNow())
            return BadRequest(new { message = "No se puede reservar en el pasado." });

        var duration = dto.EndTime - dto.StartTime;
        if (duration.TotalMinutes < 15)
            return BadRequest(new { message = "La duración mínima es 15 minutos." });

        if ((dto.StartTime - _clock.UtcNow()).TotalDays > 90)
            return BadRequest(new { message = "No se puede reservar con más de 90 días de anticipación." });

        var space = await _spaceRepo.GetPublicCoworkingByIdAsync(dto.SpaceId);
        if (space == null)
            return NotFound(new { message = "Espacio no encontrado o no disponible para coworking." });

        var org = await _orgRepo.GetByIdAsync(space.OrganizationId);
        var zone = AppTimeZone.Resolve(org?.TimeZoneId);

        var outsideHours = BusinessHoursPolicy.Validate(
            space.BusinessHours,
            space.MinDurationMinutes,
            space.MaxDurationMinutes,
            AppTimeZone.ToLocal(dto.StartTime, zone),
            AppTimeZone.ToLocal(dto.EndTime, zone));

        if (outsideHours != null)
            return BadRequest(new { message = outsideHours });

        if (await _reservationRepo.HasSpaceOverlapAsync(dto.SpaceId, dto.StartTime, dto.EndTime))
            return Conflict(new { message = "El espacio ya está reservado en ese horario." });

        var reservation = new Reservation
        {
            OrganizationId = space.OrganizationId,
            UserId = GetUserId(),
            Type = ReservationType.Space,
            TargetId = dto.SpaceId,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Purpose = dto.Purpose,
            Status = space.RequiresApproval ? "Pending" : "Confirmed"
        };

        var id = await _reservationRepo.CreateAsync(reservation);

        if (space.RequiresApproval)
        {
            await _approvalRepo.CreateAsync(new Approval
            {
                OrganizationId = space.OrganizationId,
                ReservationId = id,
                Status = "Pending"
            });
        }
        else
        {
            // El QR de check-in solo se genera si la organización dueña del espacio tiene el check-in habilitado.
            if (org?.CheckinEnabled == true)
            {
                await _checkinRepo.CreateAsync(new Checkin
                {
                    OrganizationId = space.OrganizationId,
                    ReservationId = id,
                    QrToken = Guid.NewGuid().ToString("N")
                });
            }
        }

        var created = await _reservationRepo.GetByIdAsync(id, space.OrganizationId);
        return CreatedAtAction(nameof(GetMyReservations), ToReservationDto(created!));
    }

    [HttpDelete("reservations/{id}")]
    public async Task<IActionResult> CancelReservation(int id)
    {
        var reservations = await _reservationRepo.GetAllByUserIdAsync(GetUserId());
        var reservation = reservations.FirstOrDefault(r => r.Id == id);

        if (reservation == null)
            return NotFound(new { message = "Reserva no encontrada." });

        if (reservation.Status is "Cancelled" or "Rejected")
            return BadRequest(new { message = "La reserva ya está cancelada o rechazada." });

        if (reservation.EndTime <= _clock.UtcNow())
            return BadRequest(new { message = "No se puede cancelar una reserva que ya terminó." });

        await _reservationRepo.DeleteAsync(id, reservation.OrganizationId);
        return Ok(new { message = "Reserva cancelada." });
    }
}
