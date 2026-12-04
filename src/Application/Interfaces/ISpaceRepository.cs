namespace Application.Interfaces;

using Application.Scheduling;
using Domain.Entities;

public interface ISpaceRepository
{
    Task<Space?> GetByIdAsync(int id, int organizationId);
    Task<IEnumerable<Space>> GetAllAsync(int organizationId, bool includeInactive = false);
    Task<IEnumerable<Space>> GetAllCoworkingPublicAsync();
    Task<Space?> GetPublicCoworkingByIdAsync(int id);
    Task<int> CreateAsync(Space space);
    Task<bool> UpdateAsync(Space space);
    Task<bool> DeleteAsync(int id, int organizationId);
    Task<TargetHistory> GetHistoryAsync(int id, int organizationId, DateTime now);
    Task<IReadOnlyList<string>> RemoveAsync(int id, int organizationId);
    Task ArchiveAsync(int id, int organizationId, DateTime archivedAt);
    Task ReplaceBusinessHoursAsync(int spaceId, IEnumerable<BusinessHours> hours);
}