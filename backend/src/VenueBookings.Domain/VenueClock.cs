namespace VenueBookings.Domain;

/// <summary>
/// The venue's wall clock: "now" and "today" as the venue sees them, whatever time zone the server or the user is in.
/// </summary>
public sealed class VenueClock(TimeProvider timeProvider, TimeZoneInfo venueTimeZone)
{
    public DateTime Now() => TimeZoneInfo.ConvertTime(timeProvider.GetUtcNow(), venueTimeZone).DateTime;

    public DateOnly Today() => DateOnly.FromDateTime(Now());
}
