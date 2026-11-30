namespace Application.Interfaces;

using Application.DTOs.Organizations;
using Application.Organizations;
using Domain.Entities;

public interface IOrganizationRepository
{
    Task<Organization?> GetByIdAsync(int id);
    Task<IEnumerable<Organization>> GetAllAsync();
    Task<int> CreateAsync(CreateOrganizationDto dto, Subscription subscription, SubscriptionEvent created);
    Task<bool> UpdateAsync(int id, UpdateOrganizationDto dto);
    Task<bool> UpdateLocationAsync(int id, OrganizationLocationDto dto);
    Task<bool> UpdateServicesAsync(int id, OrganizationServicesDto dto);
    Task<bool> DeactivateAsync(int id);
    Task<bool> ActivateAsync(int id);
    Task<OrganizationMoneyHistory> GetMoneyHistoryAsync(int id);
    Task<IReadOnlyList<string>?> DeleteAsync(int id);
    Task ArchiveAsync(int id, DateTime archivedAt);
}
