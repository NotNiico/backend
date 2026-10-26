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

    private static readonly TimeSpan PaymentHold = TimeSpan.FromMinutes(15);

    private readonly ISpaceRepository _spaceRepo;
    private readonly IReservationRepository _reservationRepo;
    private readonly IPaymentRepository _paymentRepo;
    private readonly IOrganizationRepository _orgRepo;
    private readonly ICoworkingBookingService _booking;
    private readonly IFileStorage _storage;
    private readonly TimeProvider _clock;

    public CoworkingController(
        ISpaceRepository spaceRepo,
        IReservationRepository reservationRepo,
        IPaymentRepository paymentRepo,
        IOrganizationRepository orgRepo,
        ICoworkingBookingService booking,
        IFileStorage storage,
        TimeProvider clock)
    {
        _spaceRepo = spaceRepo;
        _reservationRepo = reservationRepo;
        _paymentRepo = paymentRepo;
        _orgRepo = orgRepo;
        _booking = booking;
        _storage = storage;
        _clock = clock;
    }

    private int GetUserId() =>
        int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

    private static LocationDto? ToLocationDto(Organization o)
    {
        if (o.Address is null && o.Neighborhood is null && o.City is null && o.Latitude is null)
            return null;

        return new LocationDto
        {
            Address = o.Address,
            Neighborhood = o.Neighborhood,
            City = o.City,
            Latitude = o.Latitude,
            Longitude = o.Longitude
        };
    }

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
            Location = ToLocationDto(s.Organization),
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
        var reservations = (await _reservationRepo.GetAllByUserIdAsync(GetUserId())).ToList();
        var payments = await _paymentRepo.GetByReservationIdsAsync(reservations.Select(r => r.Id));
        var now = _clock.UtcNow();

        return Ok(reservations.Select(r =>
            CoworkingReservationDto.From(r, payments.GetValueOrDefault(r.Id), now)));
    }

    [HttpGet("reservations/{id}")]
    public async Task<IActionResult> GetReservation(int id)
    {
        var reservation = await _reservationRepo.GetByIdForUserAsync(id, GetUserId());
        if (reservation == null)
            return NotFound(new { message = "Reserva no encontrada." });

        var payment = await _paymentRepo.GetByReservationIdAsync(id);
        return Ok(CoworkingReservationDto.From(reservation, payment, _clock.UtcNow()));
    }

    [HttpPost("reservations")]
    public async Task<IActionResult> CreateReservation([FromBody] CreateCoworkingReservationDto dto)
    {
        if (!User.IsInRole("EmpleadoExterno"))
            return Forbid();

        var now = _clock.UtcNow();

        if (dto.StartTime >= dto.EndTime)
            return BadRequest(new { message = "La hora de inicio debe ser anterior a la de fin." });

        if (dto.StartTime < now)
            return BadRequest(new { message = "No se puede reservar en el pasado." });

        if ((dto.StartTime - now).TotalDays > 90)
            return BadRequest(new { message = "No se puede reservar con más de 90 días de anticipación." });

        var space = await _spaceRepo.GetPublicCoworkingByIdAsync(dto.SpaceId);
        if (space == null)
            return NotFound(new { message = "Espacio no encontrado o no disponible para coworking." });

        var org = await _orgRepo.GetByIdAsync(space.OrganizationId);
        var zone = AppTimeZone.Resolve(org?.TimeZoneId);
        var localStart = AppTimeZone.ToLocal(dto.StartTime, zone);
        var localEnd = AppTimeZone.ToLocal(dto.EndTime, zone);

        var outsideHours = BusinessHoursPolicy.Validate(
            space.BusinessHours, space.MinDurationMinutes, space.MaxDurationMinutes, localStart, localEnd);

        if (outsideHours != null)
            return BadRequest(new { message = outsideHours });

        if (await _reservationRepo.HasSpaceOverlapAsync(dto.SpaceId, dto.StartTime, dto.EndTime))
            return Conflict(new { message = "El espacio ya está reservado en ese horario." });

        var quote = CoworkingPricing.Quote(space.Rate!, space.BusinessHours, localStart, localEnd);

        var id = await _reservationRepo.CreateAsync(new Reservation
        {
            OrganizationId = space.OrganizationId,
            UserId = GetUserId(),
            Type = ReservationType.Space,
            TargetId = dto.SpaceId,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            Purpose = dto.Purpose,
            Status = "PendingPayment",
            HoldUntil = now + PaymentHold
        });

        await _paymentRepo.CreateAsync(new Payment
        {
            OrganizationId = space.OrganizationId,
            ReservationId = id,
            Amount = quote.Total,
            Currency = quote.Currency,
            Status = PaymentStatus.Pending
        });

        var created = await _reservationRepo.GetByIdAsync(id, space.OrganizationId);
        var payment = await _paymentRepo.GetByReservationIdAsync(id);

        return CreatedAtAction(nameof(GetReservation), new { id }, CoworkingReservationDto.From(created!, payment, now));
    }

    [HttpPost("reservations/{id}/pay")]
    [EnableRateLimiting(AuthController.CredentialsPolicy)]
    public async Task<IActionResult> Pay(int id, [FromBody] PayReservationDto dto)
    {
        var reservation = await _reservationRepo.GetByIdForUserAsync(id, GetUserId());
        if (reservation == null)
            return NotFound(new { message = "Reserva no encontrada." });

        try
        {
            var attempt = await _booking.PayAsync(reservation, dto.ToCard());

            if (!attempt.Approved)
                return StatusCode(StatusCodes.Status402PaymentRequired,
                    new { message = attempt.Message, code = attempt.StatusDetail });

            return Ok(CoworkingReservationDto.From(attempt.Reservation, attempt.Payment, _clock.UtcNow()));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("reservations/{id}")]
    public async Task<IActionResult> CancelReservation(int id)
    {
        var reservation = await _reservationRepo.GetByIdForUserAsync(id, GetUserId());

        if (reservation == null)
            return NotFound(new { message = "Reserva no encontrada." });

        if (reservation.Status is "Cancelled" or "Rejected" or "Expired")
            return BadRequest(new { message = "La reserva ya está cancelada, rechazada o vencida." });

        if (reservation.EndTime <= _clock.UtcNow())
            return BadRequest(new { message = "No se puede cancelar una reserva que ya terminó." });

        var outcome = await _booking.CancelAsync(reservation);
        return Ok(new { message = "Reserva cancelada.", refunded = outcome.Refunded, refundedAmount = outcome.RefundedAmount });
    }
}
