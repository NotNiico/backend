namespace Api.Controllers;

using System.Security.Claims;
using Api.Extensions;
using Api.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Exceptions;
using Application.Geo;
using Application.Interfaces;
using Application.Scheduling;
using Application.Subscriptions;
using Application.Time;
using Domain.Entities;
using Domain.Enums;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SpacesController : ControllerBase
{
    private const int MaxImagesPerSpace = 6;

    private readonly ISpaceRepository _spaceRepo;
    private readonly IReservationRepository _reservationRepo;
    private readonly ISpaceImageRepository _imageRepo;
    private readonly IFileStorage _storage;
    private readonly ISubscriptionService _subscriptions;
    private readonly TimeProvider _clock;

    public SpacesController(
        ISpaceRepository spaceRepo,
        IReservationRepository reservationRepo,
        ISpaceImageRepository imageRepo,
        IFileStorage storage,
        ISubscriptionService subscriptions,
        TimeProvider clock)
    {
        _spaceRepo = spaceRepo;
        _reservationRepo = reservationRepo;
        _imageRepo = imageRepo;
        _storage = storage;
        _subscriptions = subscriptions;
        _clock = clock;
    }

    private int GetOrganizationId() => User.GetOrganizationId();

    private async Task<string?> ValidateCoworkingAsync(int orgId, bool wasCoworking, bool isCoworking)
    {
        if (!isCoworking || wasCoworking)
            return null;

        var access = await _subscriptions.GetAccessAsync(orgId);
        return CoworkingPublishing.ValidateSpace(access.CoworkingEnabled, wasCoworking, isCoworking);
    }

    private SpaceDto ToDto(Space s) => new()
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
        MinDurationMinutes = s.MinDurationMinutes,
        MaxDurationMinutes = s.MaxDurationMinutes,
        CreatedAt = s.CreatedAt,
        Images = s.Images
            .Select(i => new SpaceImageDto
            {
                Id = i.Id,
                Url = Request.ToAbsoluteUrl(i.Url)!,
                ThumbnailUrl = Request.ToAbsoluteUrl(_storage.ThumbnailUrlFor(i.Url))!,
                SortOrder = i.SortOrder
            })
            .ToList(),
        BusinessHours = s.BusinessHours
            .OrderBy(h => h.DayOfWeek)
            .Select(BusinessHoursPolicy.ToDto)
            .ToList()
    };

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive = false)
    {
        var orgId = GetOrganizationId();
        var spaces = await _spaceRepo.GetAllAsync(orgId, includeInactive && User.IsInRole("Administrador"));

        return Ok(spaces.Select(ToDto));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var orgId = GetOrganizationId();
        var space = await _spaceRepo.GetByIdAsync(id, orgId);

        if (space == null)
            return NotFound(new { message = "Espacio no encontrado." });

        return Ok(ToDto(space));
    }

    [HttpPost]
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Create([FromBody] CreateSpaceDto dto)
    {
        var orgId = GetOrganizationId();

        var minDuration = dto.MinDurationMinutes ?? BusinessHoursPolicy.DefaultMinDurationMinutes;
        var maxDuration = dto.MaxDurationMinutes ?? BusinessHoursPolicy.DefaultMaxDurationMinutes;

        if (BusinessHoursPolicy.ValidateDurationLimits(minDuration, maxDuration) is { } limitsError)
            return BadRequest(new { message = limitsError });

        if (await ValidateCoworkingAsync(orgId, false, dto.IsCoworking) is string coworkingError)
            return BadRequest(new { message = coworkingError });

        if (await _subscriptions.CheckLimitAsync(orgId, PlanLimit.Spaces) is string planError)
            return BadRequest(new { message = planError, code = PlanLimits.ErrorCode });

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
            RequiresApproval = dto.RequiresApproval,
            MinDurationMinutes = minDuration,
            MaxDurationMinutes = maxDuration
        };

        var id = await _spaceRepo.CreateAsync(space);

        var hours = BusinessHoursPolicy.Default(id);
        if (dto.BusinessHours is { Count: > 0 })
        {
            if (!BusinessHoursPolicy.TryParse(dto.BusinessHours, id, out var parsed, out var error))
                return BadRequest(new { message = error });
            hours = parsed;
        }
        await _spaceRepo.ReplaceBusinessHoursAsync(id, hours);

        var created = await _spaceRepo.GetByIdAsync(id, orgId);

        return CreatedAtAction(nameof(GetById), new { id }, ToDto(created!));
    }

    [HttpPut("{id}")]
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSpaceDto dto)
    {
        var orgId = GetOrganizationId();
        var existing = await _spaceRepo.GetByIdAsync(id, orgId);

        if (existing == null)
            return NotFound(new { message = "Espacio no encontrado." });

        if (await ValidateCoworkingAsync(orgId, existing.IsCoworking, dto.IsCoworking) is string coworkingError)
            return BadRequest(new { message = coworkingError });

        if (!existing.IsActive && dto.IsActive
            && await _subscriptions.CheckLimitAsync(orgId, PlanLimit.Spaces) is string planError)
            return BadRequest(new { message = planError, code = PlanLimits.ErrorCode });

        existing.Name = dto.Name;
        existing.Description = dto.Description;
        existing.Capacity = dto.Capacity;
        existing.Type = dto.Type;
        existing.HasProjector = dto.HasProjector;
        existing.HasSound = dto.HasSound;
        existing.IsCoworking = dto.IsCoworking;
        existing.RequiresApproval = dto.RequiresApproval;
        existing.IsActive = dto.IsActive;
        existing.MinDurationMinutes = dto.MinDurationMinutes ?? existing.MinDurationMinutes;
        existing.MaxDurationMinutes = dto.MaxDurationMinutes ?? existing.MaxDurationMinutes;

        if (BusinessHoursPolicy.ValidateDurationLimits(
                existing.MinDurationMinutes, existing.MaxDurationMinutes) is { } limitsError)
            return BadRequest(new { message = limitsError });

        List<BusinessHours>? hours = null;
        if (dto.BusinessHours is { Count: > 0 })
        {
            if (!BusinessHoursPolicy.TryParse(dto.BusinessHours, id, out var parsed, out var error))
                return BadRequest(new { message = error });
            hours = parsed;
        }

        await _spaceRepo.UpdateAsync(existing);

        if (hours != null)
            await _spaceRepo.ReplaceBusinessHoursAsync(id, hours);

        return Ok(new { message = "Espacio actualizado." });
    }

    [HttpDelete("{id}")]
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Delete(int id)
    {
        var orgId = GetOrganizationId();
        var result = await _spaceRepo.DeleteAsync(id, orgId);

        if (!result)
            return NotFound(new { message = "Espacio no encontrado." });

        return Ok(new { message = "Espacio dado de baja." });
    }

    [HttpGet("{id}/removal")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> GetRemoval(int id)
    {
        var orgId = GetOrganizationId();
        if (await _spaceRepo.GetByIdAsync(id, orgId) == null)
            return NotFound(new { message = "Espacio no encontrado." });

        return Ok(TargetRemovalDto.From(await _spaceRepo.GetHistoryAsync(id, orgId, _clock.UtcNow())));
    }

    [HttpDelete("{id}/permanent")]
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Remove(int id)
    {
        var orgId = GetOrganizationId();
        if (await _spaceRepo.GetByIdAsync(id, orgId) == null)
            return NotFound(new { message = "Espacio no encontrado." });

        var history = await _spaceRepo.GetHistoryAsync(id, orgId, _clock.UtcNow());
        switch (TargetRemoval.Decide(history))
        {
            case TargetRemovalKind.Blocked:
                return Conflict(new { message = TargetRemoval.BlockedMessage(history) });

            case TargetRemovalKind.Delete:
                foreach (var image in await _spaceRepo.RemoveAsync(id, orgId))
                    _storage.DeleteImage(image);
                return Ok(new { deleted = true, message = "Espacio eliminado." });

            default:
                await _spaceRepo.ArchiveAsync(id, orgId, _clock.UtcNow());
                return Ok(new { deleted = false, message = "El espacio se quitó del panel. Su historial de reservas se conserva." });
        }
    }

    [HttpGet("{id}/availability")]
    public async Task<IActionResult> GetAvailability(int id, [FromQuery] DateTime from, [FromQuery] DateTime to)
    {
        var orgId = GetOrganizationId();

        var invalidRange = ReservationWindow.ValidateRange(from, to);
        if (invalidRange != null)
            return BadRequest(new { message = invalidRange });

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

    [HttpPost("{id}/images")]
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    [RequestSizeLimit(ImageUploadExtensions.MaxFileSizeBytes + 8192)]
    public async Task<IActionResult> UploadImage(int id, IFormFile file, CancellationToken ct)
    {
        var orgId = GetOrganizationId();

        var space = await _spaceRepo.GetByIdAsync(id, orgId);
        if (space == null)
            return NotFound(new { message = "Espacio no encontrado." });

        var (_, error) = file.ValidateImage();
        if (error != null)
            return BadRequest(new { message = error });

        var current = await _imageRepo.CountBySpaceAsync(id, orgId);
        if (current >= MaxImagesPerSpace)
            return BadRequest(new { message = $"Máximo {MaxImagesPerSpace} imágenes por espacio." });

        await using var stream = file.OpenReadStream();

        StoredImage stored;
        try
        {
            stored = await _storage.SaveImageAsync(stream, $"spaces/{id}", ct);
        }
        catch (InvalidImageException ex)
        {
            return BadRequest(new { message = ex.Message });
        }

        SpaceImage saved;
        try
        {
            saved = await _imageRepo.CreateAsync(new SpaceImage
            {
                OrganizationId = orgId,
                SpaceId = id,
                Url = stored.Url
            });
        }
        catch
        {
            _storage.DeleteImage(stored.Url);
            throw;
        }

        return Created($"/api/spaces/{id}/images/{saved.Id}", new SpaceImageDto
        {
            Id = saved.Id,
            Url = Request.ToAbsoluteUrl(saved.Url)!,
            ThumbnailUrl = Request.ToAbsoluteUrl(_storage.ThumbnailUrlFor(saved.Url))!,
            SortOrder = saved.SortOrder
        });
    }

    [HttpDelete("{id}/images/{imageId}")]
    [RequireActiveSubscription]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> DeleteImage(int id, int imageId)
    {
        var orgId = GetOrganizationId();

        var image = await _imageRepo.GetByIdAsync(imageId, orgId);
        if (image == null || image.SpaceId != id)
            return NotFound(new { message = "Imagen no encontrada." });

        await _imageRepo.DeleteAsync(imageId, orgId);
        _storage.DeleteImage(image.Url);

        return Ok(new { message = "Imagen eliminada." });
    }
}