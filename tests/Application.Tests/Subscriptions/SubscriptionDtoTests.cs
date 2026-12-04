namespace Application.Tests.Subscriptions;

using Application.DTOs.Subscriptions;
using Application.Subscriptions;
using Domain.Entities;
using Domain.Enums;
using Xunit;

public class SubscriptionDtoTests
{
    private static readonly Plan Lite = new()
    {
        Id = 2, Code = Plan.LiteCode, Name = "Lite", MonthlyPrice = 59900, Currency = "ARS",
        MaxSpaces = 10, MaxResources = 10, MaxUsers = 50
    };

    private static Subscription Sub(bool complimentary = false, decimal? custom = null) => new()
    {
        PlanId = Lite.Id, Plan = Lite, Status = SubscriptionStatus.Active,
        IsComplimentary = complimentary, CustomMonthlyPrice = custom
    };

    [Fact]
    public void The_price_is_the_plan_custom_or_zero_when_complimentary()
    {
        Assert.Equal(59900, SubscriptionSummaryDto.EffectiveMonthlyPrice(Sub()));
        Assert.Equal(40000, SubscriptionSummaryDto.EffectiveMonthlyPrice(Sub(custom: 40000)));
        Assert.Equal(0, SubscriptionSummaryDto.EffectiveMonthlyPrice(Sub(complimentary: true, custom: 40000)));
    }

    [Fact]
    public void Usage_pairs_each_count_with_its_limit()
    {
        var dto = SubscriptionDto.Build(Sub(), new PlanUsage(14, 3, 47, 3), []);

        Assert.Equal(14, dto.Usage.Spaces.Used);
        Assert.Equal(10, dto.Usage.Spaces.Max);
        Assert.True(dto.Usage.Spaces.AtLimit);
        Assert.False(dto.Usage.Resources.AtLimit);
        Assert.Equal(50, dto.Usage.Users.Used);
        Assert.True(dto.Usage.Users.AtLimit);
        Assert.Equal(3, dto.Usage.InvitedUsers);
    }

    [Fact]
    public void Only_a_trial_says_which_plan_comes_next()
    {
        var trial = Sub();
        trial.Status = SubscriptionStatus.Trial;

        Assert.Equal("Lite", SubscriptionDto.Build(trial, new PlanUsage(0, 0, 0, 0), [], Lite).NextPlanName);
        Assert.Null(SubscriptionDto.Build(Sub(), new PlanUsage(0, 0, 0, 0), [], Lite).NextPlanName);
    }

    [Fact]
    public void No_limit_is_never_at_limit()
    {
        Assert.False(new PlanUsageItemDto { Used = 1000, Max = null }.AtLimit);
    }

    [Fact]
    public void Internal_notices_are_left_out_of_the_history()
    {
        var events = new[]
        {
            new SubscriptionEvent { Kind = SubscriptionEventKind.Created, ToPlanName = "Demo" },
            new SubscriptionEvent { Kind = SubscriptionEventKind.TrialEndingNotified },
            new SubscriptionEvent { Kind = SubscriptionEventKind.PlanChanged, FromPlanName = "Demo", ToPlanName = "Lite" }
        };

        var dto = SubscriptionDto.Build(Sub(), new PlanUsage(0, 0, 0, 0), events);

        Assert.Equal([SubscriptionEventKind.Created, SubscriptionEventKind.PlanChanged], dto.Events.Select(e => e.Kind));
    }
}
