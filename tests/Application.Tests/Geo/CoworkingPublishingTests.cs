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
}
