namespace Application.Tests.Subscriptions;

using Application.Subscriptions;
using Domain.Entities;
using Xunit;

public class PlanLimitsTests
{
    private static readonly Plan Lite = new()
    {
        Code = Plan.LiteCode, Name = "Lite", MaxSpaces = 10, MaxResources = 10, MaxUsers = 50,
        CoworkingEnabled = false, CheckinEnabled = false
    };

    private static readonly Plan Premium = new()
    {
        Code = Plan.PremiumCode, Name = "Premium", CoworkingEnabled = true, CheckinEnabled = true
    };

    [Fact]
    public void Below_the_limit_passes()
    {
        Assert.Null(PlanLimits.CheckSpaces(Lite, 9));
    }

    [Fact]
    public void At_the_limit_the_next_one_is_rejected()
    {
        Assert.Equal(
            "El plan Lite permite hasta 10 espacios activos. Para sumar más, se puede cambiar de plan desde Mi plan.",
            PlanLimits.CheckSpaces(Lite, 10));
    }

    [Fact]
    public void Over_the_limit_after_a_downgrade_is_still_rejected()
    {
        Assert.NotNull(PlanLimits.CheckResources(Lite, 14));
    }

    [Fact]
    public void Users_count_pending_invitations_in_the_message()
    {
        Assert.Equal(
            "El plan Lite permite hasta 50 usuarios, contando las invitaciones pendientes. Para sumar más, se puede cambiar de plan desde Mi plan.",
            PlanLimits.CheckUsers(Lite, 50));
    }

    [Fact]
    public void No_limit_never_rejects()
    {
        Assert.Null(PlanLimits.CheckSpaces(Premium, 10_000));
        Assert.Null(PlanLimits.CheckResources(Premium, 10_000));
        Assert.Null(PlanLimits.CheckUsers(Premium, 10_000));
    }

    [Fact]
    public void Users_are_active_plus_invited()
    {
        var usage = new PlanUsage(Spaces: 0, Resources: 0, ActiveUsers: 47, InvitedUsers: 3);

        Assert.Equal(50, usage.Users);
        Assert.NotNull(PlanLimits.Check(Lite, PlanLimit.Users, usage));
        Assert.Null(PlanLimits.Check(Lite, PlanLimit.Spaces, usage));
    }

    [Fact]
    public void Turning_on_a_feature_the_plan_lacks_is_rejected()
    {
        Assert.Equal("El plan Lite no incluye el coworking público.", PlanLimits.CheckFeatures(Lite, false, true, false, false));
        Assert.Equal("El plan Lite no incluye el check-in.", PlanLimits.CheckFeatures(Lite, false, false, false, true));
    }

    [Fact]
    public void A_feature_already_on_survives_a_downgrade()
    {
        Assert.Null(PlanLimits.CheckFeatures(Lite, true, true, true, true));
    }

    [Fact]
    public void Turning_features_off_is_always_allowed()
    {
        Assert.Null(PlanLimits.CheckFeatures(Lite, true, false, true, false));
    }

    [Fact]
    public void A_plan_with_the_features_allows_turning_them_on()
    {
        Assert.Null(PlanLimits.CheckFeatures(Premium, false, true, false, true));
    }
}
