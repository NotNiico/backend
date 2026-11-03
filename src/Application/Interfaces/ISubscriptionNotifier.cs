namespace Application.Interfaces;

using Application.Subscriptions;
using Domain.Entities;

public interface ISubscriptionNotifier
{
    Task TrialEndingAsync(Organization organization, Plan trialPlan, Plan nextPlan, DateTime trialEndsAt, PlanUsage usage);
    Task TrialEndedAsync(Organization organization, Plan trialPlan, Plan nextPlan, PlanUsage usage);
}
