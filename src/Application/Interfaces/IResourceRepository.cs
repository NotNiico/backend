namespace Application.Interfaces;

using Application.Scheduling;
using Domain.Entities;

public interface IResourceRepository
{
    Task<Resource?> GetByIdAsync(int id, int organizationId);
    Task<IEnumerable<Resource>> GetAllAsync(int organizationId, bool includeInactive = false);
    Task<int> CreateAsync(Resource resource);
    Task<bool> UpdateAsync(Resource resource);
    Task<bool> UpdateImageAsync(int id, int organizationId, string? imageUrl);
    Task<bool> DeleteAsync(int id, int organizationId);
    Task<TargetHistory> GetHistoryAsync(int id, int organizationId, DateTime now);
    Task<string?> RemoveAsync(int id, int organizationId);
    Task ArchiveAsync(int id, int organizationId, DateTime archivedAt);
    Task ReplaceBusinessHoursAsync(int resourceId, IEnumerable<BusinessHours> hours);
}
