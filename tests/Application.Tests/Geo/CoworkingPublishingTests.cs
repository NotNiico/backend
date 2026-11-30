namespace Application.Tests.Geo;

using Application.Geo;
using Xunit;

public class CoworkingPublishingTests
{
    [Fact]
    public void NotPublishingNeedsNothing()
    {
        Assert.Null(CoworkingPublishing.Validate(false, null, null, null, null));
    }

    [Fact]
    public void PublishingWithFullLocationIsValid()
    {
        Assert.Null(CoworkingPublishing.Validate(true, "Av. Santa Fe 3200", "Buenos Aires", -34.5887m, -58.4116m));
    }

    [Fact]
    public void PublishingWithoutAddressIsRejected()
    {
        Assert.Equal(CoworkingPublishing.MissingLocation, CoworkingPublishing.Validate(true, " ", "Buenos Aires", -34.5887m, -58.4116m));
    }

    [Fact]
    public void PublishingWithoutCityIsRejected()
    {
        Assert.Equal(CoworkingPublishing.MissingLocation, CoworkingPublishing.Validate(true, "Av. Santa Fe 3200", null, -34.5887m, -58.4116m));
    }

    [Fact]
    public void PublishingWithoutCoordinatesIsRejected()
    {
        Assert.Equal(CoworkingPublishing.MissingLocation, CoworkingPublishing.Validate(true, "Av. Santa Fe 3200", "Buenos Aires", null, null));
    }

    [Fact]
    public void EnabledOrganizationCanMarkSpaces()
    {
        Assert.Null(CoworkingPublishing.ValidateSpace(true, false, true));
    }

    [Fact]
    public void DisabledOrganizationCannotMarkNewSpaces()
    {
        Assert.Equal(CoworkingPublishing.OrganizationDisabled, CoworkingPublishing.ValidateSpace(false, false, true));
    }

    [Fact]
    public void DisabledOrganizationKeepsSpacesAlreadyMarked()
    {
        Assert.Null(CoworkingPublishing.ValidateSpace(false, true, true));
    }

    [Fact]
    public void DisabledOrganizationCanUnmarkSpaces()
    {
        Assert.Null(CoworkingPublishing.ValidateSpace(false, true, false));
    }

    [Fact]
    public void A_location_is_complete_with_address_city_and_coordinates()
    {
        Assert.True(CoworkingPublishing.HasLocation("Av. Santa Fe 3200", "Buenos Aires", -34.58m, -58.41m));
        Assert.False(CoworkingPublishing.HasLocation("Av. Santa Fe 3200", "Buenos Aires", null, null));
        Assert.False(CoworkingPublishing.HasLocation(null, "Buenos Aires", -34.58m, -58.41m));
        Assert.False(CoworkingPublishing.HasLocation("Av. Santa Fe 3200", " ", -34.58m, -58.41m));
    }

    [Fact]
    public void Coworking_activates_when_the_first_location_is_loaded_and_the_plan_includes_it()
    {
        Assert.True(CoworkingPublishing.ActivatesWithLocation(true, false, false, true));
    }

    [Theory]
    [InlineData(false, false, false, true)]
    [InlineData(true, true, false, true)]
    [InlineData(true, false, true, true)]
    [InlineData(true, false, false, false)]
    public void Coworking_stays_as_it_was_in_any_other_case(bool planIncludes, bool enabled, bool hadLocation, bool hasLocation)
    {
        Assert.False(CoworkingPublishing.ActivatesWithLocation(planIncludes, enabled, hadLocation, hasLocation));
    }
}
