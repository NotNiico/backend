namespace Application.Tests.Subscriptions;

using Application.Subscriptions;
using Domain.Entities;
using Xunit;

public class PlanChangeTests
{
    private static readonly Plan Demo = new()
    {
        Code = Plan.DemoCode, Name = "Demo", TrialDays = 30, MonthlyPrice = 0, IsActive = true, SortOrder = 1,
        MaxSpaces = 3, CoworkingEnabled = true, CheckinEnabled = true, ReportsEnabled = true
    };

    private static readonly Plan Lite = new()
    {
        Code = Plan.LiteCode, Name = "Lite", MonthlyPrice = 59900, IsActive = true, SortOrder = 2,
        MaxSpaces = 10, MaxResources = 10, MaxUsers = 50
    };

    private static readonly Plan Pro = new()
    {
        Code = Plan.ProCode, Name = "Pro", MonthlyPrice = 109900, IsActive = true, SortOrder = 3,
        MaxSpaces = 25, MaxResources = 25, MaxUsers = 150, CheckinEnabled = true, ReportsEnabled = true
    };

    private static readonly Plan Premium = new()
    {
        Code = Plan.PremiumCode, Name = "Premium", MonthlyPrice = 179900, IsActive = true, SortOrder = 4,
        CoworkingEnabled = true, CheckinEnabled = true, ReportsEnabled = true
    };

    [Fact]
    public void A_middle_plan_does_not_change_the_entry_plan()
    {
        Assert.Same(Lite, PlanChange.EntryPlan([Demo, Premium, Pro, Lite]));
    }

    [Fact]
    public void Going_from_premium_to_pro_loses_only_coworking()
    {
        Assert.Equal("el coworking público", PlanChange.JoinSpanish(PlanChange.LostFeatures(Premium, Pro)));
    }

    [Fact]
    public void Going_from_pro_to_lite_loses_checkin_and_reports()
    {
        Assert.Equal(
            "el check-in y los reportes de utilización",
            PlanChange.JoinSpanish(PlanChange.LostFeatures(Pro, Lite)));
    }

    [Fact]
    public void Going_from_premium_to_pro_lists_what_exceeds_the_pro_limits()
    {
        var usage = new PlanUsage(Spaces: 30, Resources: 12, ActiveUsers: 140, InvitedUsers: 20);

        Assert.Equal(["30 espacios activos de 25", "160 usuarios de 150"], PlanChange.ExceededLimits(Pro, usage));
    }

    [Fact]
    public void The_entry_plan_is_the_cheapest_paid_plan_on_offer()
    {
        Assert.Same(Lite, PlanChange.EntryPlan([Demo, Premium, Lite]));
    }

    [Fact]
    public void An_inactive_cheapest_plan_is_skipped()
    {
        var retired = new Plan { Code = "Old", MonthlyPrice = 10, IsActive = false };

        Assert.Same(Lite, PlanChange.EntryPlan([retired, Premium, Lite]));
    }

    [Fact]
    public void Without_paid_plans_there_is_no_entry_plan()
    {
        Assert.Null(PlanChange.EntryPlan([Demo]));
    }

    [Fact]
    public void Going_from_demo_to_lite_loses_coworking_checkin_and_reports()
    {
        Assert.Equal(
            "el coworking público, el check-in y los reportes de utilización",
            PlanChange.JoinSpanish(PlanChange.LostFeatures(Demo, Lite)));
    }

    [Fact]
    public void Going_up_loses_nothing()
    {
        Assert.Empty(PlanChange.LostFeatures(Lite, Premium));
    }

    [Fact]
    public void Only_limits_over_the_new_plan_are_listed()
    {
        var usage = new PlanUsage(Spaces: 14, Resources: 10, ActiveUsers: 49, InvitedUsers: 3);

        Assert.Equal(["14 espacios activos de 10", "52 usuarios de 50"], PlanChange.ExceededLimits(Lite, usage));
        Assert.Empty(PlanChange.ExceededLimits(Premium, usage));
    }
}
