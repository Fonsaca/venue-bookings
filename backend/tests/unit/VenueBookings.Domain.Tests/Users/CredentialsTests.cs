using VenueBookings.Domain.Users;
using VenueBookings.TestSupport.Users;

namespace VenueBookings.Domain.Tests.Users;

public sealed class CredentialsTests
{
    private readonly FakePasswordHasher _passwordHasher = new();

    [Theory]
    [InlineData(null, "correct-horse", new[] { "email" })]
    [InlineData("ava@venue.test", "", new[] { "password" })]
    [InlineData(" ", null, new[] { "email", "password" })]
    public void Empty_fields_are_required(string? email, string? password, string[] fieldsInError)
    {
        var credentials = Credentials.Create(email, password);

        Assert.False(credentials.IsValid);
        Assert.Equal(fieldsInError, credentials.Errors.ToDictionary().Keys.Order(StringComparer.Ordinal));
        Assert.All(credentials.Errors.ToDictionary().Values, messages => Assert.EndsWith("is required.", Assert.Single(messages), StringComparison.Ordinal));
    }

    [Fact]
    public void The_right_password_authenticates_the_user()
    {
        var user = new UserBuilder().WithPassword("correct-horse").Build(_passwordHasher);
        var credentials = Credentials.Create(" AVA@venue.test ", "correct-horse").Value!;

        Assert.Equal(user.Email, credentials.Email);
        Assert.Same(user, credentials.Authenticate(user, _passwordHasher));
    }

    [Fact]
    public void A_wrong_password_authenticates_nobody()
    {
        var user = new UserBuilder().WithPassword("correct-horse").Build(_passwordHasher);
        var credentials = Credentials.Create("ava@venue.test", "wrong-horse").Value!;

        Assert.Null(credentials.Authenticate(user, _passwordHasher));
    }

    [Fact]
    public void An_unknown_email_still_checks_a_password_so_it_takes_as_long_as_a_wrong_password()
    {
        var credentials = Credentials.Create("nobody@venue.test", "correct-horse").Value!;

        Assert.Null(credentials.Authenticate(null, _passwordHasher));
        Assert.Equal(1, _passwordHasher.Verifications);
    }
}
