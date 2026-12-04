namespace Application.Tests.Subscriptions;

using Application.Subscriptions;
using Domain.Entities;
using Domain.Enums;
using Xunit;

public class SubscriptionScheduleTests
{
    private static DateTime Utc(int year, int month, int day, int hour = 12) =>
        new(year, month, day, hour, 0, 0, DateTimeKind.Utc);

    private static Subscription Trial(DateTime endsAt) =>
        new() { Status = SubscriptionStatus.Trial, TrialEndsAt = endsAt, CurrentPeriodEnd = endsAt };

    private static Subscription Active(DateTime periodEnd, bool complimentary = false, bool cancelAtPeriodEnd = false) =>
        new()
        {
            Status = SubscriptionStatus.Active, CurrentPeriodEnd = periodEnd,
            IsComplimentary = complimentary, CancelAtPeriodEnd = cancelAtPeriodEnd
        };

    private static Subscription PastDue(bool withCard) =>
        new() { Status = SubscriptionStatus.PastDue, CurrentPeriodEnd = Utc(2027, 1, 17), CardToken = withCard ? "sim_4242" : null };

    private static SubscriptionInvoice Pending(DateTime dueAt, int attempts) =>
        new() { Status = InvoiceStatus.Pending, DueAt = dueAt, AttemptCount = attempts };

    [Fact]
    public void The_trial_ends_after_its_days()
    {
        Assert.Equal(Utc(2026, 12, 1), SubscriptionSchedule.TrialEnd(Utc(2026, 11, 1), 30));
    }

    [Fact]
    public void The_first_period_lasts_a_month()
    {
        Assert.Equal(Utc(2026, 12, 17), SubscriptionSchedule.FirstPeriodEnd(Utc(2026, 11, 17)));
    }

    [Fact]
    public void The_anniversary_of_the_31st_does_not_drift_after_a_short_month()
    {
        var feb = SubscriptionSchedule.NextPeriodEnd(Utc(2026, 12, 31), Utc(2027, 1, 31));
        var mar = SubscriptionSchedule.NextPeriodEnd(Utc(2027, 1, 31), feb);
        var apr = SubscriptionSchedule.NextPeriodEnd(feb, mar);
        var may = SubscriptionSchedule.NextPeriodEnd(mar, apr);

        Assert.Equal(Utc(2027, 2, 28), feb);
        Assert.Equal(Utc(2027, 3, 31), mar);
        Assert.Equal(Utc(2027, 4, 30), apr);
        Assert.Equal(Utc(2027, 5, 31), may);
    }

    [Fact]
    public void An_ordinary_anniversary_keeps_its_day_and_time()
    {
        Assert.Equal(Utc(2027, 1, 17, 9), SubscriptionSchedule.NextPeriodEnd(Utc(2026, 11, 17, 9), Utc(2026, 12, 17, 9)));
    }

    [Fact]
    public void Dates_are_written_in_spanish_in_the_organization_zone()
    {
        Assert.Equal("30 de noviembre de 2026", SubscriptionSchedule.DateText(Utc(2026, 12, 1, 2), "America/Argentina/Buenos_Aires"));
    }

    [Fact]
    public void Ending_soon_is_the_last_seven_days()
    {
        var endsAt = Utc(2026, 12, 1);

        Assert.False(SubscriptionSchedule.TrialEndingSoon(endsAt, Utc(2026, 11, 23, 11)));
        Assert.True(SubscriptionSchedule.TrialEndingSoon(endsAt, Utc(2026, 11, 24)));
        Assert.False(SubscriptionSchedule.TrialEndingSoon(endsAt, endsAt));
    }

    [Fact]
    public void Retries_come_two_and_five_days_after_the_due_date_and_then_stop()
    {
        var due = Utc(2026, 12, 17);

        Assert.Equal(due, SubscriptionSchedule.NextRetryAt(due, 0));
        Assert.Equal(Utc(2026, 12, 19), SubscriptionSchedule.NextRetryAt(due, 1));
        Assert.Equal(Utc(2026, 12, 22), SubscriptionSchedule.NextRetryAt(due, 2));
        Assert.Null(SubscriptionSchedule.NextRetryAt(due, 3));
    }

    [Fact]
    public void Suspension_comes_seven_days_after_the_due_date()
    {
        Assert.Equal(Utc(2026, 12, 24), SubscriptionSchedule.SuspendsAt(Utc(2026, 12, 17)));
    }

    [Fact]
    public void A_trial_far_from_its_end_has_nothing_to_do()
    {
        Assert.Equal(LifecycleStep.None, SubscriptionSchedule.NextStep(Trial(Utc(2026, 12, 1)), null, Utc(2026, 11, 10), false));
    }

    [Fact]
    public void A_trial_ending_soon_is_notified_once()
    {
        var trial = Trial(Utc(2026, 12, 1));

        Assert.Equal(LifecycleStep.NotifyTrialEnding, SubscriptionSchedule.NextStep(trial, null, Utc(2026, 11, 26), false));
        Assert.Equal(LifecycleStep.None, SubscriptionSchedule.NextStep(trial, null, Utc(2026, 11, 26), true));
    }

    [Fact]
    public void An_expired_trial_ends_even_if_it_was_never_notified()
    {
        Assert.Equal(LifecycleStep.EndTrial, SubscriptionSchedule.NextStep(Trial(Utc(2026, 12, 1)), null, Utc(2026, 12, 1), false));
    }

    [Fact]
    public void An_active_period_in_course_has_nothing_to_do()
    {
        Assert.Equal(LifecycleStep.None, SubscriptionSchedule.NextStep(Active(Utc(2026, 12, 17)), null, Utc(2026, 12, 16), false));
    }

    [Fact]
    public void A_paid_period_that_ends_is_charged()
    {
        Assert.Equal(LifecycleStep.ChargeRenewal, SubscriptionSchedule.NextStep(Active(Utc(2026, 12, 17)), null, Utc(2026, 12, 17), false));
    }

    [Fact]
    public void A_complimentary_period_renews_without_charging()
    {
        Assert.Equal(LifecycleStep.RenewComplimentary,
            SubscriptionSchedule.NextStep(Active(Utc(2026, 12, 17), complimentary: true), null, Utc(2026, 12, 17), false));
    }

    [Fact]
    public void A_cancellation_applies_at_the_end_of_the_period()
    {
        var cancelling = Active(Utc(2026, 12, 17), cancelAtPeriodEnd: true);

        Assert.Equal(LifecycleStep.None, SubscriptionSchedule.NextStep(cancelling, null, Utc(2026, 12, 16), false));
        Assert.Equal(LifecycleStep.ApplyCancellation, SubscriptionSchedule.NextStep(cancelling, null, Utc(2026, 12, 17), false));
    }

    [Fact]
    public void Past_due_with_a_card_retries_on_schedule()
    {
        var due = Utc(2026, 12, 17);

        Assert.Equal(LifecycleStep.None, SubscriptionSchedule.NextStep(PastDue(true), Pending(due, 1), Utc(2026, 12, 18), false));
        Assert.Equal(LifecycleStep.RetryPayment, SubscriptionSchedule.NextStep(PastDue(true), Pending(due, 1), Utc(2026, 12, 19), false));
        Assert.Equal(LifecycleStep.None, SubscriptionSchedule.NextStep(PastDue(true), Pending(due, 3), Utc(2026, 12, 23), false));
    }

    [Fact]
    public void Past_due_without_a_card_waits_for_a_manual_payment()
    {
        Assert.Equal(LifecycleStep.None, SubscriptionSchedule.NextStep(PastDue(false), Pending(Utc(2026, 12, 17), 0), Utc(2026, 12, 20), false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Past_due_is_suspended_after_the_grace_days(bool withCard)
    {
        var due = Utc(2026, 12, 17);

        Assert.Equal(LifecycleStep.Suspend, SubscriptionSchedule.NextStep(PastDue(withCard), Pending(due, 3), Utc(2026, 12, 24), false));
    }

    [Theory]
    [InlineData(SubscriptionStatus.Suspended)]
    [InlineData(SubscriptionStatus.Cancelled)]
    public void Suspended_and_cancelled_are_left_alone(SubscriptionStatus status)
    {
        var sub = new Subscription { Status = status, CurrentPeriodEnd = Utc(2026, 1, 1) };

        Assert.Equal(LifecycleStep.None, SubscriptionSchedule.NextStep(sub, null, Utc(2026, 12, 1), false));
    }
}
