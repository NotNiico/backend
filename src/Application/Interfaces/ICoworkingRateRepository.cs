namespace Application.Interfaces;

using Domain.Entities;

public interface ICoworkingRateRepository
{
    Task<CoworkingRate?> GetByIdAsync(int id, int organizationId);
    Task<IEnumerable<CoworkingRate>> GetAllByOrganizationAsync(int organizationId);
    Task<IEnumerable<CoworkingRate>> GetBySpaceIdAsync(int spaceId, int organizationId);
    Task<int> CreateAsync(CoworkingRate rate);
    Task<bool> UpdateAsync(CoworkingRate rate, int organizationId);
    Task<bool> DeleteAsync(int id, int organizationId);
}
