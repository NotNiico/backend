namespace Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Application.DTOs;
using Application.Interfaces;
using Domain.Entities;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ResourcesController : ControllerBase
{
    private readonly IResourceRepository _resourceRepo;

    public ResourcesController(IResourceRepository resourceRepo)
    {
        _resourceRepo = resourceRepo;
    }

    private int GetOrganizationId()
    {
        return int.Parse(User.FindFirst("OrganizationId")!.Value);
    }

    private static ResourceDto ToDto(Resource r) => new()
    {
        Id = r.Id,
        Name = r.Name,
        Category = r.Category,
        Description = r.Description,
        Quantity = r.Quantity,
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
}
