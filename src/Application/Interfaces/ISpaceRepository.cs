namespace Application.Interfaces;

using Domain.Entities;

public interface ISpaceRepository
{
    Task<Space?> GetByIdAsync(int id, int organizationId);
    Task<IEnumerable<Space>> GetAllAsync(int organizationId);
    Task<IEnumerable<Space>> GetAllCoworkingPublicAsync();
    Task<Space?> GetPublicCoworkingByIdAsync(int id);
    Task<int> CreateAsync(Space space);
    Task<bool> UpdateAsync(Space space);
    Task<bool> DeleteAsync(int id, int organizationId);
    Task ReplaceBusinessHoursAsync(int spaceId, IEnumerable<BusinessHours> hours);
}