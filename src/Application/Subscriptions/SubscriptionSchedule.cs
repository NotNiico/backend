namespace Application.Subscriptions;

using System.Globalization;
using Application.Time;
using Domain.Entities;
using Domain.Enums;

public enum LifecycleStep
{
    None,
    NotifyTrialEnding,
    EndTrial,
    RenewComplimentary,
    ChargeRenewal,
    RetryPayment,
    Suspend,
    ApplyCancellation
}

public static class SubscriptionSchedule
{
    public const int TrialNoticeDays = 7;
    public const int GraceDays = 7;

    private static readonly int[] RetryDays = [2, 5];

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-AR");

    public static DateTime TrialEnd(DateTime startUtc, int trialDays) => startUtc.AddDays(trialDays);

    public static DateTime FirstPeriodEnd(DateTime startUtc) => startUtc.AddMonths(1);

    public static DateTime NextPeriodEnd(DateTime periodStartUtc, DateTime periodEndUtc)
    {
        var anchorDay = Math.Max(periodStartUtc.Day, periodEndUtc.Day);
        var next = periodEndUtc.AddMonths(1);
        var day = Math.Min(anchorDay, DateTime.DaysInMonth(next.Year, next.Month));
        return new DateTime(next.Year, next.Month, day, 0, 0, 0, periodEndUtc.Kind).Add(periodEndUtc.TimeOfDay);
    }

    public static bool TrialEndingSoon(DateTime trialEndsAtUtc, DateTime utcNow) =>
        utcNow < trialEndsAtUtc && trialEndsAtUtc - utcNow <= TimeSpan.FromDays(TrialNoticeDays);

    public static DateTime SuspendsAt(DateTime dueAtUtc) => dueAtUtc.AddDays(GraceDays);

    public static DateTime? NextRetryAt(DateTime dueAtUtc, int attemptCount)
    {
        if (attemptCount == 0) return dueAtUtc;
        var index = attemptCount - 1;
        return index < RetryDays.Length ? dueAtUtc.AddDays(RetryDays[index]) : null;
    }

    public static string DateText(DateTime utc, string timeZoneId) =>
        AppTimeZone.ToLocal(utc, AppTimeZone.Resolve(timeZoneId)).ToString("d 'de' MMMM 'de' yyyy", Culture);

    public static LifecycleStep NextStep(
        Subscription subscription, SubscriptionInvoice? pendingInvoice, DateTime utcNow, bool trialEndingNotified)
    {
        switch (subscription.Status)
        {
            case SubscriptionStatus.Trial:
                var trialEndsAt = subscription.TrialEndsAt ?? subscription.CurrentPeriodEnd;
                if (utcNow >= trialEndsAt) return LifecycleStep.EndTrial;
                if (!trialEndingNotified && TrialEndingSoon(trialEndsAt, utcNow)) return LifecycleStep.NotifyTrialEnding;
                return LifecycleStep.None;

            case SubscriptionStatus.Active when utcNow >= subscription.CurrentPeriodEnd:
                if (subscription.CancelAtPeriodEnd) return LifecycleStep.ApplyCancellation;
                return subscription.IsComplimentary ? LifecycleStep.RenewComplimentary : LifecycleStep.ChargeRenewal;

            case SubscriptionStatus.PastDue when pendingInvoice is not null:
                if (utcNow >= SuspendsAt(pendingInvoice.DueAt)) return LifecycleStep.Suspend;
                if (subscription.CardToken is not null
                    && NextRetryAt(pendingInvoice.DueAt, pendingInvoice.AttemptCount) is DateTime retryAt
                    && utcNow >= retryAt)
                    return LifecycleStep.RetryPayment;
                return LifecycleStep.None;

            default:
                return LifecycleStep.None;
        }
    }
}
