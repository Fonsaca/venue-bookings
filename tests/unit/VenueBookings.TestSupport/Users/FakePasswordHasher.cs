using VenueBookings.Domain.Users;

namespace VenueBookings.TestSupport.Users;

public sealed class FakePasswordHasher : IPasswordHasher
{
    private const string Prefix = "hashed:";

    public int Verifications { get; private set; }

    public string Hash(string password) => Prefix + password;

    public bool Verify(string? passwordHash, string password)
    {
        Verifications++;
        return passwordHash == Prefix + password;
    }
}
