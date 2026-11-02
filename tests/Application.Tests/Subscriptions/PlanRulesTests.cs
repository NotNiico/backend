namespace Application.Tests.Subscriptions;

using Application.DTOs.Subscriptions;
using Application.Subscriptions;
using Domain.Entities;
using Xunit;

public class PlanRulesTests
{
    private static readonly Plan Demo = new() { Code = Plan.DemoCode, Name = "Demo", TrialDays = 30, IsActive = true };
    private static readonly Plan Lite = new() { Code = Plan.LiteCode, Name = "Lite", IsActive = true };

    private static UpdatePlanDto Dto(decimal price = 59900, int? trialDays = null, bool active = true) =>
        new() { Name = "Lite", MonthlyPrice = price, TrialDays = trialDays, IsActive = active };

    [Fact]
    public void A_valid_update_passes()
    {
        Assert.Null(PlanRules.ValidateUpdate(Lite, Dto()));
        Assert.Null(PlanRules.ValidateUpdate(Demo, Dto(price: 0, trialDays: 14)));
    }

    [Fact]
    public void Prices_are_whole_pesos()
    {
        Assert.Equal(PlanRules.WholePesos, PlanRules.ValidateUpdate(Lite, Dto(price: 59900.5m)));
        Assert.Equal(PlanRules.WholePesos, PlanRules.ValidateAssignment(new AssignPlanDto { CustomMonthlyPrice = 100.25m }));
        Assert.Null(PlanRules.ValidateAssignment(new AssignPlanDto { CustomMonthlyPrice = 100m }));
    }

    [Fact]
    public void The_trial_keeps_its_days_and_the_others_do_not_get_any()
    {
        Assert.NotNull(PlanRules.ValidateUpdate(Demo, Dto(price: 0, trialDays: null)));
        Assert.NotNull(PlanRules.ValidateUpdate(Lite, Dto(trialDays: 30)));
    }

    [Fact]
    public void The_demo_cannot_be_deactivated_but_a_paid_plan_can()
    {
        Assert.NotNull(PlanRules.ValidateUpdate(Demo, Dto(price: 0, trialDays: 30, active: false)));
        Assert.Null(PlanRules.ValidateUpdate(Lite, Dto(active: false)));
    }

    [Fact]
    public void Apply_copies_the_editable_fields()
    {
        var plan = new Plan { Code = Plan.LiteCode, Name = "Lite" };
        PlanRules.Apply(plan, new UpdatePlanDto
        {
            Name = "  Lite  ", MonthlyPrice = 64900, MaxSpaces = 12, MaxUsers = 60, CheckinEnabled = true, SortOrder = 2, IsActive = true
        });

        Assert.Equal("Lite", plan.Name);
        Assert.Equal(64900, plan.MonthlyPrice);
        Assert.Equal(12, plan.MaxSpaces);
        Assert.Null(plan.MaxResources);
        Assert.True(plan.CheckinEnabled);
        Assert.Equal(Plan.LiteCode, plan.Code);
    }
}
