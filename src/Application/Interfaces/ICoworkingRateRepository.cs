namespace Application.Interfaces;

using Application.DTOs;
using Domain.Entities;

public interface ICoworkingRateRepository
{
    Task<IEnumerable<SpaceRateDto>> GetSpacesWithRatesAsync(int organizationId);
    Task<CoworkingRate?> GetBySpaceIdAsync(int spaceId, int organizationId);
    Task UpsertAsync(CoworkingRate rate);
    Task<bool> DeleteBySpaceIdAsync(int spaceId, int organizationId);
}
