namespace Application.Interfaces;

using Application.DTOs.Organizations;
using Application.Subscriptions;
using Domain.Entities;

public interface ISubscriptionService
{
    Task<Subscription> GetAsync(int organizationId);
    Task<SubscriptionCapabilities> GetAccessAsync(int organizationId);
    Task<string?> CheckLimitAsync(int organizationId, PlanLimit limit);
    Task<int> CreateOrganizationAsync(CreateOrganizationDto dto, int? planId, int createdByUserId);
    Task<Subscription> AssignPlanAsync(int organizationId, PlanAssignment assignment, int byUserId);
    Task CancelOnDeactivateAsync(int organizationId, int byUserId);
}
