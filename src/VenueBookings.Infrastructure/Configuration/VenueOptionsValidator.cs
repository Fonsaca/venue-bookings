using Microsoft.Extensions.Options;

namespace VenueBookings.Infrastructure.Configuration;

public sealed class VenueOptionsValidator : IValidateOptions<VenueOptions>
{
    public ValidateOptionsResult Validate(string? name, VenueOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.TimeZone))
        {
            return ValidateOptionsResult.Fail("Venue:TimeZone is required (an IANA id such as America/New_York).");
        }

        return TimeZoneInfo.TryFindSystemTimeZoneById(options.TimeZone, out _)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"Venue:TimeZone '{options.TimeZone}' is not a known time zone.");
    }
}
