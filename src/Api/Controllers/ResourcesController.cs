namespace Api.Controllers;

using Api.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Exceptions;
using Application.Interfaces;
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

    public ResourcesController(
        IResourceRepository resourceRepo,
        IReservationRepository reservationRepo,
        IFileStorage storage)
    {
        _resourceRepo = resourceRepo;
        _reservationRepo = reservationRepo;
        _storage = storage;
    }

    private int GetOrganizationId() => User.GetOrganizationId();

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
        CreatedAt = r.CreatedAt
    };

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var orgId = GetOrganizationId();
        var resources = await _resourceRepo.GetAllAsync(orgId);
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
            RequiresApproval = dto.RequiresApproval
        };

        var id = await _resourceRepo.CreateAsync(resource);
        var created = await _resourceRepo.GetByIdAsync(id, orgId);

        return CreatedAtAction(nameof(GetById), new { id }, ToDto(created!));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateResourceDto dto)
    {
        var orgId = GetOrganizationId();
        var existing = await _resourceRepo.GetByIdAsync(id, orgId);

        if (existing == null)
            return NotFound(new { message = "Recurso no encontrado." });

        existing.Name = dto.Name;
        existing.Category = dto.Category;
        existing.Description = dto.Description;
        existing.Quantity = dto.Quantity;
        existing.RequiresApproval = dto.RequiresApproval;
        existing.IsActive = dto.IsActive;

        await _resourceRepo.UpdateAsync(existing);
        return Ok(new { message = "Recurso actualizado." });
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Delete(int id)
    {
        var orgId = GetOrganizationId();
        var result = await _resourceRepo.DeleteAsync(id, orgId);

        if (!result)
            return NotFound(new { message = "Recurso no encontrado." });

        return Ok(new { message = "Recurso eliminado." });
    }

    [HttpPost("{id}/image")]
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
