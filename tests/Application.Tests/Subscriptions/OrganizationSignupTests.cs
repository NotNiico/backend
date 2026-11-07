namespace Application.Tests.Subscriptions;

using Application.Subscriptions;
using Domain.Entities;
using Domain.Enums;
using Xunit;

public class OrganizationSignupTests
{
    private static User PendingAdmin() => new()
    {
        Id = 10,
        OrganizationId = 5,
        RoleId = (int)RoleType.Administrador,
        Email = "ana@empresa.com",
        FullName = "Ana",
        IsActive = false,
        HasPendingInvitation = true
    };

    [Fact]
    public void An_administrator_who_never_activated_gets_a_new_link()
    {
        Assert.True(OrganizationSignup.CanResendActivation(PendingAdmin()));
    }

    [Fact]
    public void An_active_account_gets_nothing()
    {
        var user = PendingAdmin();
        user.IsActive = true;
        Assert.False(OrganizationSignup.CanResendActivation(user));
    }

    [Fact]
    public void A_deactivated_account_without_a_pending_invitation_gets_nothing()
    {
        var user = PendingAdmin();
        user.HasPendingInvitation = false;
        Assert.False(OrganizationSignup.CanResendActivation(user));
    }

    [Theory]
    [InlineData(RoleType.Empleado)]
    [InlineData(RoleType.EmpleadoExterno)]
    [InlineData(RoleType.SuperAdmin)]
    public void Only_administrators_register_organizations(RoleType role)
    {
        var user = PendingAdmin();
        user.RoleId = (int)role;
        Assert.False(OrganizationSignup.CanResendActivation(user));
    }

    [Fact]
    public void A_user_without_an_organization_gets_nothing()
    {
        var user = PendingAdmin();
        user.OrganizationId = null;
        Assert.False(OrganizationSignup.CanResendActivation(user));
    }
}
