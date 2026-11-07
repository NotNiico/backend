namespace Application.Tests.Subscriptions;

using Application.Subscriptions;
using Domain.Entities;
using Domain.Enums;
using Xunit;

public class SubscriptionAccessTests
{
    private static readonly Plan Lite = new() { Name = "Lite", CoworkingEnabled = false, CheckinEnabled = false, ReportsEnabled = false };
    private static readonly Plan Premium = new() { Name = "Premium", CoworkingEnabled = true, CheckinEnabled = true, ReportsEnabled = true };

    private static Organization Org(bool coworking = true, bool checkin = true) =>
        new() { CoworkingPublicEnabled = coworking, CheckinEnabled = checkin };

    private static Subscription Sub(Plan plan, SubscriptionStatus status, bool complimentary = false) =>
        new() { Plan = plan, Status = status, IsComplimentary = complimentary };

    [Theory]
    [InlineData(SubscriptionStatus.Trial)]
    [InlineData(SubscriptionStatus.Active)]
    [InlineData(SubscriptionStatus.PastDue)]
    public void Good_standing_can_write(SubscriptionStatus status)
    {
        Assert.True(SubscriptionAccess.Resolve(Org(), Sub(Premium, status)).CanWrite);
    }

    [Theory]
    [InlineData(SubscriptionStatus.Suspended)]
    [InlineData(SubscriptionStatus.Cancelled)]
    public void Suspended_or_cancelled_cannot_write_nor_publish(SubscriptionStatus status)
    {
        var access = SubscriptionAccess.Resolve(Org(), Sub(Premium, status));

        Assert.False(access.CanWrite);
        Assert.False(access.CoworkingEnabled);
        Assert.False(access.ReportsEnabled);
    }

    [Fact]
    public void Complimentary_premium_has_everything()
    {
        var access = SubscriptionAccess.Resolve(Org(), Sub(Premium, SubscriptionStatus.Active, complimentary: true));

        Assert.Equal(new SubscriptionCapabilities(true, true, true, true), access);
    }

    [Fact]
    public void Coworking_needs_the_flag_and_the_plan()
    {
        Assert.False(SubscriptionAccess.Resolve(Org(coworking: true), Sub(Lite, SubscriptionStatus.Active)).CoworkingEnabled);
        Assert.False(SubscriptionAccess.Resolve(Org(coworking: false), Sub(Premium, SubscriptionStatus.Active)).CoworkingEnabled);
        Assert.True(SubscriptionAccess.Resolve(Org(coworking: true), Sub(Premium, SubscriptionStatus.Active)).CoworkingEnabled);
    }

    [Fact]
    public void Checkin_needs_the_flag_and_the_plan()
    {
        Assert.False(SubscriptionAccess.Resolve(Org(checkin: true), Sub(Lite, SubscriptionStatus.Active)).CheckinEnabled);
        Assert.False(SubscriptionAccess.Resolve(Org(checkin: false), Sub(Premium, SubscriptionStatus.Active)).CheckinEnabled);
    }

    [Fact]
    public void Checkin_survives_a_suspension_so_confirmed_reservations_keep_their_code()
    {
        Assert.True(SubscriptionAccess.Resolve(Org(), Sub(Premium, SubscriptionStatus.Suspended)).CheckinEnabled);
    }
}
