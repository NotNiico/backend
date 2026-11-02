namespace Application.Interfaces;

using Application.Subscriptions;
using Domain.Entities;

public interface ISubscriptionRepository
{
    Task<Subscription?> GetByOrganizationAsync(int organizationId);
    Task<IEnumerable<Subscription>> GetAllAsync();
    Task SaveAsync(Subscription subscription, SubscriptionEvent change);
    Task<IEnumerable<SubscriptionEvent>> GetEventsAsync(int subscriptionId);
    Task<PlanUsage> GetUsageAsync(int organizationId);
}
