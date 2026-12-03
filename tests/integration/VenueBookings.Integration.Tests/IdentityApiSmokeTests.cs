using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using VenueBookings.Application.Users;
using VenueBookings.Identity.Api.Sessions;
using VenueBookings.Identity.Api.Users;

namespace VenueBookings.Integration.Tests;

[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public sealed class IdentityApiSmokeTests(PostgresFixture postgres)
{
    private static CancellationToken _cancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Register_log_in_and_read_the_current_user_against_the_real_database()
    {
        await (await postgres.CreateMigratedDbContextAsync(_cancellationToken)).DisposeAsync();
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
            builder.UseSetting("ConnectionStrings:VenueBookings", postgres.ConnectionString);
        });
        using var client = factory.CreateClient();
        var email = $"smoke-{Guid.NewGuid():N}@venue.test";

        var registered = await client.PostAsJsonAsync("/api/users", new RegisterUserRequest("Ava Collins", email, "correct-horse"), _cancellationToken);
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);

        var loggedIn = await client.PostAsJsonAsync("/api/sessions", new LogInRequest(email, "correct-horse"), _cancellationToken);
        Assert.Equal(HttpStatusCode.OK, loggedIn.StatusCode);

        var session = await loggedIn.Content.ReadFromJsonAsync<SessionResponse>(_cancellationToken);
        using var meRequest = new HttpRequestMessage(HttpMethod.Get, UserEndpoints.CurrentUserRoute);
        meRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session!.Token);
        var me = await client.SendAsync(meRequest, _cancellationToken);
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal(email, (await me.Content.ReadFromJsonAsync<UserResponse>(_cancellationToken))!.Email);
    }
}
