namespace VenueBookings.Infrastructure.Configuration;

public sealed class VenueOptions
{
    public const string SectionName = "Venue";

    public string TimeZone { get; set; } = string.Empty;
}
