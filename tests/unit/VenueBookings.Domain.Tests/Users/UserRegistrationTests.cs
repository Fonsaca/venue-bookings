using VenueBookings.Domain.Users;
using VenueBookings.TestSupport.Users;

namespace VenueBookings.Domain.Tests.Users;

public sealed class UserRegistrationTests
{
    private readonly FakePasswordHasher _passwordHasher = new();

    [Fact]
    public void Valid_data_creates_the_user_with_the_password_hashed()
    {
        var registration = User.Register("Ava Collins", "ava@venue.test", "correct-horse", false, _passwordHasher);

        Assert.True(registration.IsValid);
        Assert.Equal("Ava Collins", registration.Value.Name);
        Assert.Equal("ava@venue.test", registration.Value.Email.Value);
        Assert.Equal(_passwordHasher.Hash("correct-horse"), registration.Value.PasswordHash);
        Assert.NotEqual(Guid.Empty, registration.Value.Id);
    }

    [Fact]
    public void Email_is_trimmed_and_lowercased_and_name_is_trimmed()
    {
        var registration = User.Register("  Ava Collins ", " Ava@Venue.TEST ", "correct-horse", false, _passwordHasher);

        Assert.True(registration.IsValid);
        Assert.Equal("Ava Collins", registration.Value.Name);
        Assert.Equal("ava@venue.test", registration.Value.Email.Value);
    }

    [Fact]
    public void Email_already_registered_is_refused_on_the_email_field()
    {
        var registration = User.Register("Ava Collins", "ava@venue.test", "correct-horse", true, _passwordHasher);

        AssertOnlyError(registration.Errors.ToDictionary(), "email", "Email already registered.");
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void Name_has_at_most_100_characters(int length, bool accepted)
    {
        var registration = User.Register(new string('a', length), "ava@venue.test", "correct-horse", false, _passwordHasher);

        Assert.Equal(accepted, registration.IsValid);
        if (!accepted)
        {
            AssertOnlyError(registration.Errors.ToDictionary(), "name", "Name must have at most 100 characters.");
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Name_is_required(string? name)
    {
        var registration = User.Register(name, "ava@venue.test", "correct-horse", false, _passwordHasher);

        AssertOnlyError(registration.Errors.ToDictionary(), "name", "Name is required.");
    }

    [Theory]
    [InlineData(254, true)]
    [InlineData(255, false)]
    public void Email_has_at_most_254_characters(int length, bool accepted)
    {
        const string domain = "@venue.test";
        var email = new string('a', length - domain.Length) + domain;

        var registration = User.Register("Ava Collins", email, "correct-horse", false, _passwordHasher);

        Assert.Equal(accepted, registration.IsValid);
        if (!accepted)
        {
            AssertOnlyError(registration.Errors.ToDictionary(), "email", "Email must have at most 254 characters.");
        }
    }

    [Theory]
    [InlineData("ava.venue.test")]
    [InlineData("ava collins@venue.test")]
    [InlineData("a@b")]
    [InlineData("ava@@venue.test")]
    public void Email_must_be_a_valid_address(string email)
    {
        var registration = User.Register("Ava Collins", email, "correct-horse", false, _passwordHasher);

        AssertOnlyError(registration.Errors.ToDictionary(), "email", "Email is not a valid address.");
    }

    [Theory]
    [InlineData(7, false, "Password must have at least 8 characters.")]
    [InlineData(8, true, null)]
    [InlineData(128, true, null)]
    [InlineData(129, false, "Password must have at most 128 characters.")]
    public void Password_has_between_8_and_128_characters(int length, bool accepted, string? expectedError)
    {
        var registration = User.Register("Ava Collins", "ava@venue.test", new string('p', length), false, _passwordHasher);

        Assert.Equal(accepted, registration.IsValid);
        if (!accepted)
        {
            AssertOnlyError(registration.Errors.ToDictionary(), "password", expectedError!);
        }
    }

    [Fact]
    public void Every_field_error_is_reported_at_once()
    {
        var registration = User.Register("", "not-an-email", "short", false, _passwordHasher);

        Assert.False(registration.IsValid);
        Assert.Equal(
            ["email", "name", "password"],
            registration.Errors.ToDictionary().Keys.Order(StringComparer.Ordinal));
    }

    private static void AssertOnlyError(IReadOnlyDictionary<string, string[]> errors, string field, string message)
    {
        var entry = Assert.Single(errors);
        Assert.Equal(field, entry.Key);
        Assert.Equal([message], entry.Value);
    }
}
