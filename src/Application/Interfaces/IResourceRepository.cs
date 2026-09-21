namespace Application.Interfaces;

using Domain.Entities;

public interface IResourceRepository
{
    Task<Resource?> GetByIdAsync(int id, int organizationId);
    Task<IEnumerable<Resource>> GetAllAsync(int organizationId);
    Task<int> CreateAsync(Resource resource);
    Task<bool> UpdateAsync(Resource resource);
    Task<bool> UpdateImageAsync(int id, int organizationId, string? imageUrl);
    Task<bool> DeleteAsync(int id, int organizationId);
    Task ReplaceBusinessHoursAsync(int resourceId, IEnumerable<BusinessHours> hours);
}
