namespace Application.Tests.Geo;

using Application.DTOs.Organizations;
using Application.Geo;
using Application.Interfaces;
using Xunit;

public class LocationGeocodingTests
{
    private sealed class FakeGeocoder : IGeocoder
    {
        private readonly (decimal, decimal)? _result;
        public int Calls { get; private set; }

        public FakeGeocoder((decimal, decimal)? result) => _result = result;

        public Task<(decimal Latitude, decimal Longitude)?> GeocodeAsync(string address, string? neighborhood, string? city)
        {
            Calls++;
            return Task.FromResult<(decimal Latitude, decimal Longitude)?>(_result);
        }
    }

    private static OrganizationLocationDto Location(decimal? latitude = null, decimal? longitude = null) => new()
    {
        Address = "Av. Santa Fe 3200",
        Neighborhood = "Palermo",
        City = "Buenos Aires",
        Latitude = latitude,
        Longitude = longitude
    };

    [Fact]
    public async Task FillsCoordinatesWhenTheyAreMissing()
    {
        var location = Location();
        await LocationGeocoding.FillCoordinatesAsync(new FakeGeocoder((-34.5887123m, -58.4116456m)), location);

        Assert.Equal(-34.588712m, location.Latitude);
        Assert.Equal(-58.411646m, location.Longitude);
    }

    [Fact]
    public async Task KeepsCoordinatesThatCameInTheRequest()
    {
        var geocoder = new FakeGeocoder((-1m, -1m));
        var location = Location(-34.5m, -58.4m);
        await LocationGeocoding.FillCoordinatesAsync(geocoder, location);

        Assert.Equal(0, geocoder.Calls);
        Assert.Equal(-34.5m, location.Latitude);
    }

    [Fact]
    public async Task DoesNotLookUpWithoutAnAddress()
    {
        var geocoder = new FakeGeocoder((-1m, -1m));
        var location = new OrganizationLocationDto { City = "Buenos Aires" };
        await LocationGeocoding.FillCoordinatesAsync(geocoder, location);

        Assert.Equal(0, geocoder.Calls);
        Assert.Null(location.Latitude);
    }

    [Fact]
    public async Task NotFoundSavesWithoutCoordinatesWhenNotPublishing()
    {
        var location = Location();
        Assert.Null(await LocationGeocoding.PrepareAsync(new FakeGeocoder(null), location, false));
        Assert.Null(location.Latitude);
    }

    [Fact]
    public async Task NotFoundBlocksPublishingWithAClearMessage()
    {
        Assert.Equal(
            LocationGeocoding.NotFoundForPublishing,
            await LocationGeocoding.PrepareAsync(new FakeGeocoder(null), Location(), true));
    }

    [Fact]
    public async Task FoundAllowsPublishing()
    {
        Assert.Null(await LocationGeocoding.PrepareAsync(new FakeGeocoder((-34.58m, -58.41m)), Location(), true));
    }

    [Fact]
    public async Task HalfCoordinatesAreRejectedBeforeLookingUp()
    {
        var geocoder = new FakeGeocoder((-1m, -1m));
        Assert.NotNull(await LocationGeocoding.PrepareAsync(geocoder, Location(-34.5m), false));
        Assert.Equal(0, geocoder.Calls);
    }
}
