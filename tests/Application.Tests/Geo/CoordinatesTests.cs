namespace Application.Tests.Geo;

using Application.Geo;
using Xunit;

public class CoordinatesTests
{
    [Fact]
    public void NoneIsValid()
    {
        Assert.Null(Coordinates.Validate(null, null));
    }

    [Fact]
    public void BuenosAiresIsValid()
    {
        Assert.Null(Coordinates.Validate(-34.5887m, -58.4116m));
    }

    [Fact]
    public void ExtremesAreValid()
    {
        Assert.Null(Coordinates.Validate(-90m, -180m));
        Assert.Null(Coordinates.Validate(90m, 180m));
    }

    [Fact]
    public void OnlyOneOfThePairIsRejected()
    {
        Assert.NotNull(Coordinates.Validate(-34.5887m, null));
        Assert.NotNull(Coordinates.Validate(null, -58.4116m));
    }

    [Fact]
    public void OutOfRangeIsRejected()
    {
        Assert.NotNull(Coordinates.Validate(90.000001m, 0m));
        Assert.NotNull(Coordinates.Validate(-91m, 0m));
        Assert.NotNull(Coordinates.Validate(0m, 180.5m));
        Assert.NotNull(Coordinates.Validate(0m, -181m));
    }
}
