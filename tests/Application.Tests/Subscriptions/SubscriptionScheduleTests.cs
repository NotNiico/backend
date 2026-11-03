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

    private static Subscription Active(DateTime periodEnd, bool complimentary = false) =>
        new() { Status = SubscriptionStatus.Active, CurrentPeriodEnd = periodEnd, IsComplimentary = complimentary };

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
    public void A_trial_far_from_its_end_has_nothing_to_do()
    {
        Assert.Equal(LifecycleStep.None, SubscriptionSchedule.NextStep(Trial(Utc(2026, 12, 1)), Utc(2026, 11, 10), false));
    }

    [Fact]
    public void A_trial_ending_soon_is_notified_once()
    {
        var trial = Trial(Utc(2026, 12, 1));

        Assert.Equal(LifecycleStep.NotifyTrialEnding, SubscriptionSchedule.NextStep(trial, Utc(2026, 11, 26), false));
        Assert.Equal(LifecycleStep.None, SubscriptionSchedule.NextStep(trial, Utc(2026, 11, 26), true));
    }

    [Fact]
    public void An_expired_trial_ends_even_if_it_was_never_notified()
    {
        Assert.Equal(LifecycleStep.EndTrial, SubscriptionSchedule.NextStep(Trial(Utc(2026, 12, 1)), Utc(2026, 12, 1), false));
    }

    [Fact]
    public void An_active_period_in_course_has_nothing_to_do()
    {
        Assert.Equal(LifecycleStep.None, SubscriptionSchedule.NextStep(Active(Utc(2026, 12, 17)), Utc(2026, 12, 16), false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_ended_period_renews_while_there_is_no_billing(bool complimentary)
    {
        Assert.Equal(LifecycleStep.RenewPeriod, SubscriptionSchedule.NextStep(Active(Utc(2026, 12, 17), complimentary), Utc(2026, 12, 17), false));
    }

    [Theory]
    [InlineData(SubscriptionStatus.PastDue)]
    [InlineData(SubscriptionStatus.Suspended)]
    [InlineData(SubscriptionStatus.Cancelled)]
    public void Other_states_are_left_alone(SubscriptionStatus status)
    {
        var sub = new Subscription { Status = status, CurrentPeriodEnd = Utc(2026, 1, 1) };

        Assert.Equal(LifecycleStep.None, SubscriptionSchedule.NextStep(sub, Utc(2026, 12, 1), false));
    }
}
