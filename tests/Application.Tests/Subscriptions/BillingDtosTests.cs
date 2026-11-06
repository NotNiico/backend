namespace Application.Tests.Subscriptions;

using Application.DTOs.Subscriptions;
using Domain.Entities;
using Domain.Enums;
using Xunit;

public class BillingDtosTests
{
    private static readonly Plan Lite = new() { Name = "Lite", MonthlyPrice = 59900 };
    private static readonly Plan Premium = new() { Name = "Premium", MonthlyPrice = 179900 };

    private static DateTime Utc(int month, int day) => new(2026, month, day, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Past_due_says_when_the_suspension_comes()
    {
        var subscription = new Subscription { Status = SubscriptionStatus.PastDue, Plan = Lite };
        var pending = new SubscriptionInvoice { Status = InvoiceStatus.Pending, DueAt = Utc(12, 1) };

        Assert.Equal(Utc(12, 8), SubscriptionStatusDto.From(subscription, pending).SuspendsAt);
    }

    [Fact]
    public void Only_a_trial_carries_its_end_date()
    {
        var active = new Subscription { Status = SubscriptionStatus.Active, Plan = Lite, TrialEndsAt = Utc(10, 1) };

        Assert.Null(SubscriptionStatusDto.From(active, null).TrialEndsAt);
        Assert.Null(SubscriptionStatusDto.From(active, null).SuspendsAt);
    }

    [Fact]
    public void Recurring_revenue_counts_paying_subscriptions_only()
    {
        var subscriptions = new[]
        {
            new Subscription { Status = SubscriptionStatus.Active, Plan = Lite },
            new Subscription { Status = SubscriptionStatus.PastDue, Plan = Premium, CustomMonthlyPrice = 150000 },
            new Subscription { Status = SubscriptionStatus.Active, Plan = Premium, IsComplimentary = true },
            new Subscription { Status = SubscriptionStatus.Trial, Plan = Lite },
            new Subscription { Status = SubscriptionStatus.Suspended, Plan = Lite },
        };

        var overview = SubscriptionsOverviewDto.Build(subscriptions, [], Utc(11, 1), Utc(12, 1));

        Assert.Equal(209900, overview.MonthlyRecurringRevenue);
        Assert.Equal(2, overview.ByStatus[SubscriptionStatus.Active]);
        Assert.Equal(1, overview.Complimentary);
    }

    [Fact]
    public void Collected_is_what_was_paid_inside_the_period_and_outstanding_what_is_pending()
    {
        var invoices = new[]
        {
            new SubscriptionInvoice { Number = "A", Status = InvoiceStatus.Paid, Amount = 59900, PaidAt = Utc(11, 10) },
            new SubscriptionInvoice { Number = "B", Status = InvoiceStatus.Paid, Amount = 179900, PaidAt = Utc(10, 30) },
            new SubscriptionInvoice { Number = "C", Status = InvoiceStatus.Pending, Amount = 59900, DueAt = Utc(11, 20) },
        };

        var overview = SubscriptionsOverviewDto.Build([], invoices, Utc(11, 1), Utc(12, 1));

        Assert.Equal(59900, overview.CollectedInPeriod);
        Assert.Equal(59900, overview.Outstanding);
        Assert.Equal(3, overview.Invoices.Count);
    }
}
