namespace Application.Interfaces;

using Application.DTOs.Organizations;
using Application.DTOs.Subscriptions;
using Application.Subscriptions;
using Domain.Entities;

public interface ISubscriptionService
{
    Task<Subscription> GetAsync(int organizationId);
    Task<SubscriptionDto> GetDetailsAsync(int organizationId);
    Task<SubscriptionStatusDto?> GetStatusAsync(int organizationId);
    Task<IReadOnlyDictionary<int, Subscription>> GetAllByOrganizationAsync();
    Task<SubscriptionCapabilities> GetAccessAsync(int organizationId);
    Task<string?> CheckLimitAsync(int organizationId, PlanLimit limit);
    Task<int> CreateOrganizationAsync(CreateOrganizationDto dto, int? planId, int? createdByUserId, string? note = null, bool enablePlanCheckin = false);
    Task<Subscription> AssignPlanAsync(int organizationId, PlanAssignment assignment, int byUserId);
    Task CancelOnDeactivateAsync(int organizationId, int byUserId);
}
