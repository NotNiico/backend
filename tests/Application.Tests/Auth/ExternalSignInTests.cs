namespace Application.Tests.Auth;

using Application.Auth;
using Domain.Entities;
using Domain.Enums;
using Xunit;

public class ExternalSignInTests
{
    private static ExternalIdentity Identity(bool emailVerified = true, string? fullName = "Julia Paz") =>
        new("google-sub-1", "julia@correo.com", emailVerified, fullName);

    private static User Customer() => new()
    {
        Id = 7,
        RoleId = (int)RoleType.EmpleadoExterno,
        Email = "julia@correo.com",
        FullName = "Julia Paz",
        IsActive = true
    };

    [Fact]
    public void A_linked_customer_signs_in()
    {
        Assert.Equal(ExternalSignInAction.SignIn, ExternalSignIn.Resolve(Identity(), Customer(), null));
    }

    [Fact]
    public void A_linked_customer_signs_in_even_if_the_provider_email_is_no_longer_verified()
    {
        Assert.Equal(ExternalSignInAction.SignIn, ExternalSignIn.Resolve(Identity(emailVerified: false), Customer(), null));
    }

    [Fact]
    public void A_customer_with_the_same_verified_email_gets_linked()
    {
        Assert.Equal(ExternalSignInAction.Link, ExternalSignIn.Resolve(Identity(), null, Customer()));
    }

    [Fact]
    public void An_unknown_verified_email_creates_an_account()
    {
        Assert.Equal(ExternalSignInAction.Create, ExternalSignIn.Resolve(Identity(), null, null));
    }

    [Fact]
    public void An_unverified_email_never_links_or_creates()
    {
        var withAccount = Assert.Throws<InvalidOperationException>(
            () => ExternalSignIn.Resolve(Identity(emailVerified: false), null, Customer()));
        var withoutAccount = Assert.Throws<InvalidOperationException>(
            () => ExternalSignIn.Resolve(Identity(emailVerified: false), null, null));

        Assert.Equal(ExternalSignIn.UnverifiedEmail, withAccount.Message);
        Assert.Equal(ExternalSignIn.UnverifiedEmail, withoutAccount.Message);
    }

    [Theory]
    [InlineData(RoleType.Administrador)]
    [InlineData(RoleType.Empleado)]
    [InlineData(RoleType.SuperAdmin)]
    public void A_company_account_cannot_enter_through_the_provider(RoleType role)
    {
        var user = Customer();
        user.RoleId = (int)role;

        var byEmail = Assert.Throws<InvalidOperationException>(() => ExternalSignIn.Resolve(Identity(), null, user));
        var linked = Assert.Throws<InvalidOperationException>(() => ExternalSignIn.Resolve(Identity(), user, null));

        Assert.Equal(ExternalSignIn.NotACustomer, byEmail.Message);
        Assert.Equal(ExternalSignIn.NotACustomer, linked.Message);
    }

    [Fact]
    public void A_deactivated_customer_cannot_enter()
    {
        var user = Customer();
        user.IsActive = false;

        var linked = Assert.Throws<InvalidOperationException>(() => ExternalSignIn.Resolve(Identity(), user, null));
        var byEmail = Assert.Throws<InvalidOperationException>(() => ExternalSignIn.Resolve(Identity(), null, user));

        Assert.Equal(ExternalSignIn.InactiveAccount, linked.Message);
        Assert.Equal(ExternalSignIn.InactiveAccount, byEmail.Message);
    }

    [Theory]
    [InlineData("Google", true)]
    [InlineData("google", true)]
    [InlineData("Apple", false)]
    [InlineData("1", true)]
    [InlineData("2", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Only_known_providers_are_accepted(string? value, bool expected)
    {
        Assert.Equal(expected, ExternalSignIn.TryParseProvider(value, out _));
    }

    [Fact]
    public void The_display_name_comes_from_the_provider()
    {
        Assert.Equal("Julia Paz", ExternalSignIn.DisplayName(Identity(fullName: "  Julia Paz ")));
    }

    [Fact]
    public void Without_a_name_the_display_name_is_the_email_local_part()
    {
        Assert.Equal("julia", ExternalSignIn.DisplayName(Identity(fullName: " ")));
    }

    [Fact]
    public void A_long_name_is_cut_to_the_column_length()
    {
        var name = ExternalSignIn.DisplayName(Identity(fullName: new string('a', 150)));
        Assert.Equal(ExternalSignIn.MaxNameLength, name.Length);
    }
}
