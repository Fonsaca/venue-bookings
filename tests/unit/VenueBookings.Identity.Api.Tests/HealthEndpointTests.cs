using System.Net;
using System.Net.Http.Json;
using VenueBookings.Identity.Api.Health;

namespace VenueBookings.Identity.Api.Tests;

public sealed class HealthEndpointTests(IdentityApiFactory factory) : IClassFixture<IdentityApiFactory>
{
    [Fact]
    public async Task Health_answers_anonymous_callers_with_the_service_status()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/api/identity/health", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var health = await response.Content.ReadFromJsonAsync<HealthResponse>(TestContext.Current.CancellationToken);
        Assert.Equal(new HealthResponse("identity", "Healthy"), health);
    }
}
