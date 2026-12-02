namespace VenueBookings.Domain.Users;

/// <summary>
/// Proof that a user logged in, accepted by both APIs until it expires; sessions are never renewed.
/// </summary>
public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(60);
}
