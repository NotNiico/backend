namespace Application.Subscriptions;

using Domain.Entities;
using Domain.Enums;

public sealed record SubscriptionCapabilities(
    bool CanWrite,
    bool CoworkingEnabled,
    bool CheckinEnabled,
    bool ReportsEnabled);

public static class SubscriptionAccess
{
    public const string SuspendedCode = "subscription_suspended";

    public const string SuspendedMessage =
        "La suscripción de la organización no está activa, así que no se pueden crear ni modificar datos. Para reactivarla, se puede elegir un plan desde Mi plan.";

    public const string SuspendedReservationMessage =
        "La suscripción de la organización no está activa, así que por ahora no se pueden hacer reservas. Avisale a un administrador.";

    public static bool IsInGoodStanding(SubscriptionStatus status) =>
        status is SubscriptionStatus.Trial or SubscriptionStatus.Active or SubscriptionStatus.PastDue;

    public static SubscriptionCapabilities Resolve(Organization organization, Subscription subscription)
    {
        var plan = subscription.Plan;
        var goodStanding = IsInGoodStanding(subscription.Status);

        return new SubscriptionCapabilities(
            CanWrite: goodStanding,
            CoworkingEnabled: goodStanding && plan.CoworkingEnabled && organization.CoworkingPublicEnabled,
            CheckinEnabled: plan.CheckinEnabled && organization.CheckinEnabled,
            ReportsEnabled: goodStanding && plan.ReportsEnabled);
    }
}
