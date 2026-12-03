using Microsoft.Extensions.Time.Testing;
using VenueBookings.Domain;

namespace VenueBookings.Domain.Tests;

public sealed class VenueClockTests
{
    private static readonly TimeZoneInfo _newYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");
    private static readonly TimeZoneInfo _tokyo = TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo");

    [Fact]
    public void Now_is_the_venue_wall_clock_whatever_the_server_time_zone()
    {
        var server = new FakeTimeProvider(new DateTimeOffset(2026, 3, 14, 3, 30, 0, TimeSpan.Zero));
        server.SetLocalTimeZone(_tokyo);

        var clock = new VenueClock(server, _newYork);

        Assert.Equal(new DateTime(2026, 3, 13, 23, 30, 0), clock.Now());
    }

    [Fact]
    public void Today_is_the_venue_date_when_the_server_is_already_on_the_next_day()
    {
        var server = new FakeTimeProvider(new DateTimeOffset(2026, 3, 14, 3, 30, 0, TimeSpan.Zero));
        server.SetLocalTimeZone(_tokyo);

        var clock = new VenueClock(server, _newYork);

        Assert.Equal(new DateOnly(2026, 3, 13), clock.Today());
    }

    [Fact]
    public void Now_follows_daylight_saving_time_of_the_venue()
    {
        var winter = new VenueClock(new FakeTimeProvider(new DateTimeOffset(2026, 1, 15, 15, 0, 0, TimeSpan.Zero)), _newYork);
        var summer = new VenueClock(new FakeTimeProvider(new DateTimeOffset(2026, 7, 15, 15, 0, 0, TimeSpan.Zero)), _newYork);

        Assert.Equal(new DateTime(2026, 1, 15, 10, 0, 0), winter.Now());
        Assert.Equal(new DateTime(2026, 7, 15, 11, 0, 0), summer.Now());
    }
}
