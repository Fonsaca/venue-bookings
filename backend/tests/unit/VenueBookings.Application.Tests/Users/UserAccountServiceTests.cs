using VenueBookings.Application.Users;
using VenueBookings.Domain.Users;
using VenueBookings.TestSupport.Users;

namespace VenueBookings.Application.Tests.Users;

public sealed class UserAccountServiceTests
{
    private readonly FakeUserRepository _users = new();
    private readonly FakePasswordHasher _passwordHasher = new();
    private readonly UserAccountService _service;

    public UserAccountServiceTests() => _service = new UserAccountService(_users, _passwordHasher, new FakeTokenIssuer());

    private static CancellationToken _cancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Register_saves_the_user_and_starts_a_session()
    {
        var result = await _service.RegisterAsync(new RegisterUserRequest("Ava Collins", "ava@venue.test", "correct-horse"), _cancellationToken);

        Assert.True(result.Succeeded);
        var saved = Assert.Single(_users.Users);
        Assert.Same(saved, result.Session.User);
        Assert.Equal($"token-for-{saved.Id}", result.Session.Token.Value);
    }

    [Fact]
    public async Task Register_refuses_an_email_already_registered_in_another_case()
    {
        _users.With(new UserBuilder().WithEmail("ava@venue.test").Build());

        var result = await _service.RegisterAsync(new RegisterUserRequest("Ava Again", " AVA@venue.test", "correct-horse"), _cancellationToken);

        Assert.False(result.Succeeded);
        Assert.Equal(["Email already registered."], result.Errors.ToDictionary()["email"]);
        Assert.Single(_users.Users);
    }

    [Fact]
    public async Task Register_with_field_errors_saves_nothing()
    {
        var result = await _service.RegisterAsync(new RegisterUserRequest("", "ava@venue.test", "short"), _cancellationToken);

        Assert.False(result.Succeeded);
        Assert.False(result.CredentialsRejected);
        Assert.Equal(["name", "password"], result.Errors.ToDictionary().Keys.Order(StringComparer.Ordinal));
        Assert.Empty(_users.Users);
    }

    [Fact]
    public async Task Log_in_with_the_right_password_starts_a_session()
    {
        var user = new UserBuilder().WithEmail("ava@venue.test").WithPassword("correct-horse").Build(_passwordHasher);
        _users.With(user);

        var result = await _service.LogInAsync(new LogInRequest("Ava@Venue.test", "correct-horse"), _cancellationToken);

        Assert.True(result.Succeeded);
        Assert.Same(user, result.Session.User);
    }

    [Theory]
    [InlineData("ava@venue.test", "wrong-horse")]
    [InlineData("nobody@venue.test", "correct-horse")]
    [InlineData("not-an-email", "correct-horse")]
    public async Task Log_in_rejects_a_wrong_password_and_an_unknown_email_the_same_way(string email, string password)
    {
        _users.With(new UserBuilder().WithEmail("ava@venue.test").WithPassword("correct-horse").Build(_passwordHasher));

        var result = await _service.LogInAsync(new LogInRequest(email, password), _cancellationToken);

        Assert.False(result.Succeeded);
        Assert.True(result.CredentialsRejected);
        Assert.True(result.Errors.IsEmpty);
    }

    [Fact]
    public async Task Log_in_with_empty_fields_reports_each_one_as_required()
    {
        var result = await _service.LogInAsync(new LogInRequest("", null), _cancellationToken);

        Assert.False(result.Succeeded);
        Assert.False(result.CredentialsRejected);
        Assert.Equal(["Email is required."], result.Errors.ToDictionary()["email"]);
        Assert.Equal(["Password is required."], result.Errors.ToDictionary()["password"]);
    }

    [Fact]
    public async Task Find_by_id_returns_the_user_with_that_id_or_nothing()
    {
        var user = new UserBuilder().Build();
        _users.With(user);

        Assert.Same(user, await _service.FindByIdAsync(user.Id, _cancellationToken));
        Assert.Null(await _service.FindByIdAsync(Guid.NewGuid(), _cancellationToken));
    }
}
