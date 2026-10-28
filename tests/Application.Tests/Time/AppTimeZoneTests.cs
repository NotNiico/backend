namespace Application.Tests.Time;

using Application.Time;
using Xunit;

public class AppTimeZoneTests
{
    private static readonly TimeZoneInfo BuenosAires = AppTimeZone.Resolve(AppTimeZone.DefaultId);
    private static readonly TimeZoneInfo Madrid = AppTimeZone.Resolve("Europe/Madrid");

    [Theory]
    [InlineData(AppTimeZone.DefaultId)]
    [InlineData("Europe/Madrid")]
    [InlineData("UTC")]
    public void IsValidId_accepts_known_zones(string id)
    {
        Assert.True(AppTimeZone.IsValidId(id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Marte/Olympus_Mons")]
    public void IsValidId_rejects_missing_or_unknown_zones(string? id)
    {
        Assert.False(AppTimeZone.IsValidId(id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Marte/Olympus_Mons")]
    public void Resolve_falls_back_to_buenos_aires(string? id)
    {
        Assert.Equal(TimeSpan.FromHours(-3), AppTimeZone.Resolve(id).BaseUtcOffset);
    }

    [Fact]
    public void Resolve_returns_the_requested_zone()
    {
        Assert.Equal(TimeSpan.FromHours(1), Madrid.BaseUtcOffset);
    }

    [Fact]
    public void ToLocal_shifts_utc_to_buenos_aires()
    {
        Assert.Equal(
            new DateTime(2026, 10, 27, 9, 0, 0),
            AppTimeZone.ToLocal(new DateTime(2026, 10, 27, 12, 0, 0, DateTimeKind.Utc), BuenosAires));
    }

    [Fact]
    public void ToLocal_treats_an_unspecified_kind_as_utc()
    {
        Assert.Equal(
            new DateTime(2026, 10, 27, 9, 0, 0),
            AppTimeZone.ToLocal(new DateTime(2026, 10, 27, 12, 0, 0), BuenosAires));
    }

    [Fact]
    public void ToLocal_crosses_midnight_backwards()
    {
        Assert.Equal(
            new DateTime(2026, 10, 26, 22, 0, 0),
            AppTimeZone.ToLocal(new DateTime(2026, 10, 27, 1, 0, 0, DateTimeKind.Utc), BuenosAires));
    }

    [Fact]
    public void ToUtc_shifts_buenos_aires_wall_clock_to_utc()
    {
        Assert.Equal(
            new DateTime(2026, 10, 27, 12, 0, 0),
            AppTimeZone.ToUtc(new DateTime(2026, 10, 27, 9, 0, 0), BuenosAires));
    }

    [Fact]
    public void ToUtc_ignores_the_kind_of_the_input()
    {
        Assert.Equal(
            new DateTime(2026, 10, 27, 12, 0, 0),
            AppTimeZone.ToUtc(new DateTime(2026, 10, 27, 9, 0, 0, DateTimeKind.Utc), BuenosAires));
    }

    [Fact]
    public void ToUtc_and_ToLocal_round_trip()
    {
        var local = new DateTime(2026, 10, 27, 18, 30, 0);

        Assert.Equal(local, AppTimeZone.ToLocal(AppTimeZone.ToUtc(local, BuenosAires), BuenosAires));
    }

    [Fact]
    public void ToUtc_follows_daylight_saving_time()
    {
        Assert.Equal(
            new DateTime(2026, 1, 15, 9, 0, 0),
            AppTimeZone.ToUtc(new DateTime(2026, 1, 15, 10, 0, 0), Madrid));
        Assert.Equal(
            new DateTime(2026, 7, 15, 8, 0, 0),
            AppTimeZone.ToUtc(new DateTime(2026, 7, 15, 10, 0, 0), Madrid));
    }

    [Fact]
    public void ToUtc_moves_a_skipped_hour_forward()
    {
        Assert.Equal(
            new DateTime(2026, 3, 29, 1, 30, 0),
            AppTimeZone.ToUtc(new DateTime(2026, 3, 29, 2, 30, 0), Madrid));
    }

    [Fact]
    public void ToUtc_reads_a_repeated_hour_as_standard_time()
    {
        Assert.Equal(
            new DateTime(2026, 10, 25, 1, 30, 0),
            AppTimeZone.ToUtc(new DateTime(2026, 10, 25, 2, 30, 0), Madrid));
    }
}
