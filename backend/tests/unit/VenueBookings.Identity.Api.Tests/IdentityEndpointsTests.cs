using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VenueBookings.Application.Users;
using VenueBookings.Domain.Users;
using VenueBookings.Identity.Api.Sessions;
using VenueBookings.Identity.Api.Users;
using VenueBookings.Infrastructure.Configuration;
using VenueBookings.Infrastructure.Security;
using VenueBookings.TestSupport.Users;

namespace VenueBookings.Identity.Api.Tests;

public sealed class IdentityEndpointsTests(IdentityApiFactory factory) : IClassFixture<IdentityApiFactory>
{
    private const string _password = "correct-horse";

    private static CancellationToken _cancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Register_creates_the_account_and_returns_a_session_without_the_password()
    {
        using var client = factory.CreateClient();
        var email = UniqueEmail();

        var response = await client.PostAsJsonAsync("/api/users", new RegisterUserRequest("Ava Collins", email, _password), _cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(UserEndpoints.CurrentUserRoute, response.Headers.Location?.OriginalString);
        var body = await response.Content.ReadAsStringAsync(_cancellationToken);
        Assert.DoesNotContain(_password, body, StringComparison.Ordinal);
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);
        var session = JsonSerializer.Deserialize<SessionResponse>(body, JsonSerializerOptions.Web)!;
        Assert.Equal("Ava Collins", session.User.Name);
        Assert.Equal(email, session.User.Email);
        Assert.False(string.IsNullOrEmpty(session.Token));
    }

    [Fact]
    public async Task Register_reports_every_field_error_as_validation_problem()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/users", new RegisterUserRequest("", "a@b", "short"), _cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(_cancellationToken);
        Assert.Equal(["email", "name", "password"], problem!.Errors.Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Register_refuses_an_email_already_registered()
    {
        using var client = factory.CreateClient();
        var email = await RegisterAsync(client);

        var response = await client.PostAsJsonAsync("/api/users", new RegisterUserRequest("Ava Again", email.ToUpperInvariant(), _password), _cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(_cancellationToken);
        Assert.Equal(["Email already registered."], problem!.Errors["email"]);
    }

    [Fact]
    public async Task Log_in_returns_a_session_that_opens_the_current_user()
    {
        using var client = factory.CreateClient();
        var email = await RegisterAsync(client);

        var response = await client.PostAsJsonAsync("/api/sessions", new LogInRequest(email, _password), _cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var session = await response.Content.ReadFromJsonAsync<SessionResponse>(_cancellationToken);
        var me = await GetCurrentUserAsync(client, session!.Token);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal(session.User, await me.Content.ReadFromJsonAsync<UserResponse>(_cancellationToken));
    }

    [Fact]
    public async Task Log_in_answers_a_wrong_password_and_an_unknown_email_with_the_same_generic_message()
    {
        using var client = factory.CreateClient();
        var email = await RegisterAsync(client);

        var wrongPassword = await client.PostAsJsonAsync("/api/sessions", new LogInRequest(email, "wrong-horse"), _cancellationToken);
        var unknownEmail = await client.PostAsJsonAsync("/api/sessions", new LogInRequest(UniqueEmail(), _password), _cancellationToken);

        foreach (var response in new[] { wrongPassword, unknownEmail })
        {
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(_cancellationToken);
            Assert.Equal(SessionEndpoints.InvalidCredentialsMessage, problem!.Detail);
        }
    }

    [Fact]
    public async Task Log_in_with_empty_fields_reports_each_one_as_required()
    {
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/sessions", new LogInRequest("", ""), _cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(_cancellationToken);
        Assert.Equal(["Email is required."], problem!.Errors["email"]);
        Assert.Equal(["Password is required."], problem.Errors["password"]);
    }

    [Fact]
    public async Task Current_user_needs_a_token()
    {
        using var client = factory.CreateClient();

        var response = await GetCurrentUserAsync(client, token: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(59, HttpStatusCode.OK)]
    [InlineData(61, HttpStatusCode.Unauthorized)]
    public async Task A_session_lasts_60_minutes(int minutesAgo, HttpStatusCode expected)
    {
        using var client = factory.CreateClient();
        var user = new UserBuilder().WithEmail(UniqueEmail()).Build();
        factory.Users.With(user);
        var token = IssueTokenAt(user, DateTimeOffset.UtcNow.AddMinutes(-minutesAgo));

        var response = await GetCurrentUserAsync(client, token);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Current_user_answers_an_empty_ok_when_the_account_no_longer_exists()
    {
        using var client = factory.CreateClient();
        var userNotStored = new UserBuilder().WithEmail(UniqueEmail()).Build();
        var token = IssueTokenAt(userNotStored, DateTimeOffset.UtcNow);

        var response = await GetCurrentUserAsync(client, token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsStringAsync(_cancellationToken));
    }

    [Fact]
    public async Task A_token_signed_with_another_key_is_refused()
    {
        using var client = factory.CreateClient();
        var user = new UserBuilder().WithEmail(UniqueEmail()).Build();
        factory.Users.With(user);
        var foreignOptions = Options.Create(new JwtOptions
        {
            SigningKey = new string('x', 48),
            Issuer = JwtOptions().Issuer,
            Audience = JwtOptions().Audience,
        });
        var token = new JwtTokenIssuer(foreignOptions, TimeProvider.System).Issue(user).Value;

        var response = await GetCurrentUserAsync(client, token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static string UniqueEmail() => $"user-{Guid.NewGuid():N}@venue.test";

    private static async Task<string> RegisterAsync(HttpClient client)
    {
        var email = UniqueEmail();
        var response = await client.PostAsJsonAsync("/api/users", new RegisterUserRequest("Ava Collins", email, _password), _cancellationToken);
        response.EnsureSuccessStatusCode();
        return email;
    }

    private static async Task<HttpResponseMessage> GetCurrentUserAsync(HttpClient client, string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, UserEndpoints.CurrentUserRoute);
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await client.SendAsync(request, _cancellationToken);
    }

    private JwtOptions JwtOptions() => factory.Services.GetRequiredService<IOptions<JwtOptions>>().Value;

    private string IssueTokenAt(User user, DateTimeOffset issuedAt) =>
        new JwtTokenIssuer(Options.Create(JwtOptions()), new FakeTimeProvider(issuedAt)).Issue(user).Value;
}
