using VenueBookings.Domain.Users;

namespace VenueBookings.TestSupport.Users;

public sealed class FakePasswordHasher : IPasswordHasher
{
    private const string _prefix = "hashed:";

    public int Verifications { get; private set; }

    public string Hash(string password) => _prefix + password;

    public bool Verify(string? passwordHash, string password)
    {
        Verifications++;
        return passwordHash == _prefix + password;
    }
}
