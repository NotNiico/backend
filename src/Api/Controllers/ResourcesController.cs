namespace Api.Controllers;

using Api.Extensions;
using Api.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
using Application.Scheduling;
using Application.Subscriptions;
using Application.Time;
using Domain.Entities;
using Domain.Enums;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ResourcesController : ControllerBase
{
    private readonly IResourceRepository _resourceRepo;
    private readonly IReservationRepository _reservationRepo;
    private readonly IFileStorage _storage;
    private readonly ISubscriptionService _subscriptions;
    private readonly TimeProvider _clock;

    public ResourcesController(
        IResourceRepository resourceRepo,
        IReservationRepository reservationRepo,
        IFileStorage storage,
        ISubscriptionService subscriptions,
        TimeProvider clock)
    {
        _resourceRepo = resourceRepo;
        _reservationRepo = reservationRepo;
        _storage = storage;
        _subscriptions = subscriptions;
        _clock = clock;
    }

    private int GetOrganizationId() => User.GetOrganizationId();

    private static string? ValidateLimits(Resource r) =>
        r.BookingMode == BookingMode.Daily
            ? BusinessHoursPolicy.ValidateDayLimits(r.MinDurationDays, r.MaxDurationDays)
            : BusinessHoursPolicy.ValidateDurationLimits(r.MinDurationMinutes, r.MaxDurationMinutes);

    private ResourceDto ToDto(Resource r) => new()
    {
        Id = r.Id,
        Name = r.Name,
        Category = r.Category,
        Description = r.Description,
        Quantity = r.Quantity,
        ImageUrl = Request.ToAbsoluteUrl(r.ImageUrl),
        ThumbnailUrl = Request.ToAbsoluteUrl(
            r.ImageUrl is null ? null : _storage.ThumbnailUrlFor(r.ImageUrl)),
        RequiresApproval = r.RequiresApproval,
        IsActive = r.IsActive,
        BookingMode = r.BookingMode,
        MinDurationMinutes = r.MinDurationMinutes,
        MaxDurationMinutes = r.MaxDurationMinutes,
        MinDurationDays = r.MinDurationDays,
        MaxDurationDays = r.MaxDurationDays,
        CreatedAt = r.CreatedAt,
        BusinessHours = r.BusinessHours
            .OrderBy(h => h.DayOfWeek)
            .Select(BusinessHoursPolicy.ToDto)
            .ToList()
    };

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false)
    {
        var orgId = GetOrganizationId();
        var resources = await _resourceRepo.GetAllAsync(orgId, includeInactive && User.IsInRole("Administrador"));
        return Ok(resources.Select(ToDto));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var orgId = GetOrganizationId();
        var resource = await _resourceRepo.GetByIdAsync(id, orgId);

        if (resource == null)
            return NotFound(new { message = "Recurso no encontrado." });

        return Ok(ToDto(resource));
    }

    [HttpPost]
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Create([FromBody] CreateResourceDto dto)
    {
        var orgId = GetOrganizationId();

        var resource = new Resource
        {
            OrganizationId = orgId,
            Name = dto.Name,
            Category = dto.Category,
            Description = dto.Description,
            Quantity = dto.Quantity,
            RequiresApproval = dto.RequiresApproval,
            BookingMode = dto.BookingMode ?? BookingMode.Hourly,
            MinDurationMinutes = dto.MinDurationMinutes ?? BusinessHoursPolicy.DefaultMinDurationMinutes,
            MaxDurationMinutes = dto.MaxDurationMinutes ?? BusinessHoursPolicy.DefaultMaxDurationMinutes,
            MinDurationDays = dto.MinDurationDays ?? BusinessHoursPolicy.DefaultMinDurationDays,
            MaxDurationDays = dto.MaxDurationDays ?? BusinessHoursPolicy.DefaultMaxDurationDays
        };

        if (ValidateLimits(resource) is { } limitsError)
            return BadRequest(new { message = limitsError });

        if (await _subscriptions.CheckLimitAsync(orgId, PlanLimit.Resources) is string planError)
            return BadRequest(new { message = planError, code = PlanLimits.ErrorCode });

        var id = await _resourceRepo.CreateAsync(resource);

        var hours = BusinessHoursPolicy.Default(id);
        if (dto.BusinessHours is { Count: > 0 })
        {
            if (!BusinessHoursPolicy.TryParse(dto.BusinessHours, id, out var parsed, out var error))
                return BadRequest(new { message = error });
            hours = parsed;
        }
        await _resourceRepo.ReplaceBusinessHoursAsync(id, hours);

        var created = await _resourceRepo.GetByIdAsync(id, orgId);

        return CreatedAtAction(nameof(GetById), new { id }, ToDto(created!));
    }

    [HttpPut("{id}")]
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateResourceDto dto)
    {
        var orgId = GetOrganizationId();
        var existing = await _resourceRepo.GetByIdAsync(id, orgId);

        if (existing == null)
            return NotFound(new { message = "Recurso no encontrado." });

        if (!existing.IsActive && dto.IsActive
            && await _subscriptions.CheckLimitAsync(orgId, PlanLimit.Resources) is string planError)
            return BadRequest(new { message = planError, code = PlanLimits.ErrorCode });

        existing.Name = dto.Name;
        existing.Category = dto.Category;
        existing.Description = dto.Description;
        existing.Quantity = dto.Quantity;
        existing.RequiresApproval = dto.RequiresApproval;
        existing.IsActive = dto.IsActive;
        existing.BookingMode = dto.BookingMode ?? existing.BookingMode;
        existing.MinDurationMinutes = dto.MinDurationMinutes ?? existing.MinDurationMinutes;
        existing.MaxDurationMinutes = dto.MaxDurationMinutes ?? existing.MaxDurationMinutes;
        existing.MinDurationDays = dto.MinDurationDays ?? existing.MinDurationDays;
        existing.MaxDurationDays = dto.MaxDurationDays ?? existing.MaxDurationDays;

        if (ValidateLimits(existing) is { } limitsError)
            return BadRequest(new { message = limitsError });

        List<BusinessHours>? hours = null;
        if (dto.BusinessHours is { Count: > 0 })
        {
            if (!BusinessHoursPolicy.TryParse(dto.BusinessHours, id, out var parsed, out var error))
                return BadRequest(new { message = error });
            hours = parsed;
        }

        await _resourceRepo.UpdateAsync(existing);

        if (hours != null)
            await _resourceRepo.ReplaceBusinessHoursAsync(id, hours);

        return Ok(new { message = "Recurso actualizado." });
    }

    [HttpDelete("{id}")]
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Delete(int id)
    {
        var orgId = GetOrganizationId();
        var result = await _resourceRepo.DeleteAsync(id, orgId);

        if (!result)
            return NotFound(new { message = "Recurso no encontrado." });

        return Ok(new { message = "Recurso dado de baja." });
    }

    [HttpGet("{id}/removal")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> GetRemoval(int id)
    {
        var orgId = GetOrganizationId();
        if (await _resourceRepo.GetByIdAsync(id, orgId) == null)
            return NotFound(new { message = "Recurso no encontrado." });

        return Ok(TargetRemovalDto.From(await _resourceRepo.GetHistoryAsync(id, orgId, _clock.UtcNow())));
    }

    [HttpDelete("{id}/permanent")]
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Remove(int id)
    {
        var orgId = GetOrganizationId();
        if (await _resourceRepo.GetByIdAsync(id, orgId) == null)
            return NotFound(new { message = "Recurso no encontrado." });

        var history = await _resourceRepo.GetHistoryAsync(id, orgId, _clock.UtcNow());
        switch (TargetRemoval.Decide(history))
        {
            case TargetRemovalKind.Blocked:
                return Conflict(new { message = TargetRemoval.BlockedMessage(history) });

            case TargetRemovalKind.Delete:
                if (await _resourceRepo.RemoveAsync(id, orgId) is { Length: > 0 } image)
                    _storage.DeleteImage(image);
                return Ok(new { deleted = true, message = "Recurso eliminado." });

            default:
                await _resourceRepo.ArchiveAsync(id, orgId, _clock.UtcNow());
                return Ok(new { deleted = false, message = "El recurso se quitó del panel. Su historial de reservas se conserva." });
        }
    }

    [HttpPost("{id}/image")]
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    [RequestSizeLimit(ImageUploadExtensions.MaxFileSizeBytes + 8192)]
    public async Task<IActionResult> UploadImage(int id, IFormFile file, CancellationToken ct)
    {
        var orgId = GetOrganizationId();

        var resource = await _resourceRepo.GetByIdAsync(id, orgId);
        if (resource == null)
            return NotFound(new { message = "Recurso no encontrado." });

        var (_, error) = file.ValidateImage();
        if (error != null)
            return BadRequest(new { message = error });

        await using var stream = file.OpenReadStream();

        StoredImage stored;
        try
        {
            stored = await _storage.SaveImageAsync(stream, $"resources/{id}", ct);
        }
        catch (InvalidImageException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        try
        {
            await _resourceRepo.UpdateImageAsync(id, orgId, stored.Url);
        }
        catch
        {
            _storage.DeleteImage(stored.Url);
            throw;
        }

        if (!string.IsNullOrWhiteSpace(resource.ImageUrl))
            _storage.DeleteImage(resource.ImageUrl);

        return Ok(new
        {
            imageUrl = Request.ToAbsoluteUrl(stored.Url),
            thumbnailUrl = Request.ToAbsoluteUrl(stored.ThumbnailUrl)
        });
    }

    [HttpDelete("{id}/image")]
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> DeleteImage(int id)
    {
        var orgId = GetOrganizationId();

        var resource = await _resourceRepo.GetByIdAsync(id, orgId);
        if (resource == null)
            return NotFound(new { message = "Recurso no encontrado." });

        if (string.IsNullOrWhiteSpace(resource.ImageUrl))
            return BadRequest(new { message = "El recurso no tiene imagen." });

        await _resourceRepo.UpdateImageAsync(id, orgId, null);
        _storage.DeleteImage(resource.ImageUrl);

        return Ok(new { message = "Imagen eliminada." });
    }

    [HttpGet("{id}/availability")]
    public async Task<IActionResult> GetAvailability(int id, [FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        var orgId = GetOrganizationId();

        if (from >= to)
            return BadRequest(new { message = "El parámetro 'from' debe ser anterior a 'to'." });

        if ((to - from).TotalDays > 366)
            return BadRequest(new { message = "El rango máximo permitido es de 366 días." });

        var resource = await _resourceRepo.GetByIdAsync(id, orgId);
        if (resource == null)
            return NotFound(new { message = "Recurso no encontrado." });

        var reservations = await _reservationRepo.GetActiveByTargetInRangeAsync(
            ReservationType.Resource, id, from, to, orgId);

        return Ok(new ResourceAvailabilityDto
        {
            ResourceId = id,
            TotalQuantity = resource.Quantity,
            From = from,
            To = to,
            BusySlots = reservations.Select(r => new BusySlotDto
            {
                ReservationId = r.Id,
                StartTime = r.StartTime,
                EndTime = r.EndTime,
                Status = r.Status,
                Quantity = r.Quantity
            }).ToList()
        });
    }
}
