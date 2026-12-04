namespace Application.Interfaces;

using Domain.Entities;

public interface ISpaceImageRepository
{
    Task<SpaceImage?> GetByIdAsync(int id, int organizationId);
    Task<int> CountBySpaceAsync(int spaceId, int organizationId);
    Task<SpaceImage> CreateAsync(SpaceImage image);
    Task<bool> DeleteAsync(int id, int organizationId);
}
