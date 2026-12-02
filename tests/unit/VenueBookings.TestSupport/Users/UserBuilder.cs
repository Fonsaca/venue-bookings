using VenueBookings.Domain.Users;

namespace VenueBookings.TestSupport.Users;

public sealed class UserBuilder
{
    public const string DefaultPassword = "correct-horse";

    private string _name = "Ava Collins";
    private string _email = "ava@venue.test";
    private string _password = DefaultPassword;

    public UserBuilder WithName(string name)
    {
        _name = name;
        return this;
    }

    public UserBuilder WithEmail(string email)
    {
        _email = email;
        return this;
    }

    public UserBuilder WithPassword(string password)
    {
        _password = password;
        return this;
    }

    public User Build(IPasswordHasher? passwordHasher = null)
    {
        var registration = User.Register(_name, _email, _password, false, passwordHasher ?? new FakePasswordHasher());
        return registration.Value ?? throw new InvalidOperationException("The builder produced an invalid user.");
    }
}
