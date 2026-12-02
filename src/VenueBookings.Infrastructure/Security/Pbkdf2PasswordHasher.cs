using Microsoft.AspNetCore.Identity;
using VenueBookings.Domain.Users;

namespace VenueBookings.Infrastructure.Security;

public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private static readonly PasswordHasher<object> _hasher = new();
    private static readonly object _anyUser = new();
    private static readonly Lazy<string> _hashOfNoPassword = new(() => _hasher.HashPassword(_anyUser, Guid.NewGuid().ToString()));

    public string Hash(string password) => _hasher.HashPassword(_anyUser, password);

    public bool Verify(string? passwordHash, string password)
    {
        // Unknown emails are checked against a throw-away hash so both failures take the same time.
        var result = _hasher.VerifyHashedPassword(_anyUser, passwordHash ?? _hashOfNoPassword.Value, password);
        return passwordHash is not null && result != PasswordVerificationResult.Failed;
    }
}
