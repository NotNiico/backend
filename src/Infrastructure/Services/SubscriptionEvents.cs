namespace Infrastructure.Services;

using Domain.Entities;
using Domain.Enums;

public static class SubscriptionEvents
{
    public static SubscriptionEvent Of(
        SubscriptionEventKind kind, int? fromPlanId, int? toPlanId, int? byUserId, string? note = null) =>
        new()
        {
            Kind = kind,
            FromPlanId = fromPlanId,
            ToPlanId = toPlanId,
            CreatedByUserId = byUserId,
            Note = note
        };
}
