namespace Application.Subscriptions;

using Domain.Entities;
using Domain.Enums;

public enum LifecycleStep
{
    None,
    NotifyTrialEnding,
    EndTrial,
    RenewComplimentary,
    MarkPastDue,
    SuspendForNonPayment
}

public static class SubscriptionSchedule
{
    public const int TrialNoticeDays = 7;
    public const int GraceDays = 7;

    public static DateTime TrialEnd(DateTime startUtc, int trialDays) => startUtc.AddDays(trialDays);

    public static DateTime FirstPeriodEnd(DateTime startUtc) => startUtc.AddMonths(1);

    public static DateTime NextPeriodEnd(DateTime periodStartUtc, DateTime periodEndUtc)
    {
        var anchorDay = Math.Max(periodStartUtc.Day, periodEndUtc.Day);
        var next = periodEndUtc.AddMonths(1);
        var day = Math.Min(anchorDay, DateTime.DaysInMonth(next.Year, next.Month));
        return new DateTime(next.Year, next.Month, day, 0, 0, 0, periodEndUtc.Kind).Add(periodEndUtc.TimeOfDay);
    }

    public static DateTime SuspendsAt(DateTime periodEndUtc) => periodEndUtc.AddDays(GraceDays);

    public static bool TrialEndingSoon(DateTime trialEndsAtUtc, DateTime utcNow) =>
        utcNow < trialEndsAtUtc && trialEndsAtUtc - utcNow <= TimeSpan.FromDays(TrialNoticeDays);

    public static LifecycleStep NextStep(Subscription subscription, DateTime utcNow, bool trialEndingNotified)
    {
        switch (subscription.Status)
        {
            case SubscriptionStatus.Trial:
                var trialEndsAt = subscription.TrialEndsAt ?? subscription.CurrentPeriodEnd;
                if (utcNow >= trialEndsAt) return LifecycleStep.EndTrial;
                if (!trialEndingNotified && TrialEndingSoon(trialEndsAt, utcNow)) return LifecycleStep.NotifyTrialEnding;
                return LifecycleStep.None;

            case SubscriptionStatus.Active when utcNow >= subscription.CurrentPeriodEnd:
                return subscription.IsComplimentary ? LifecycleStep.RenewComplimentary : LifecycleStep.MarkPastDue;

            case SubscriptionStatus.PastDue when utcNow >= SuspendsAt(subscription.CurrentPeriodEnd):
                return LifecycleStep.SuspendForNonPayment;

            default:
                return LifecycleStep.None;
        }
    }
}
