using System.Net;
using System.Net.Http.Json;
using VenueBookings.Bookings.Api.Health;

namespace VenueBookings.Bookings.Api.Tests;

public sealed class HealthEndpointTests(BookingsApiFactory factory) : IClassFixture<BookingsApiFactory>
{
    [Fact]
    public async Task Health_answers_anonymous_callers_with_the_service_status()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/api/bookings/health", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var health = await response.Content.ReadFromJsonAsync<HealthResponse>(TestContext.Current.CancellationToken);
        Assert.Equal(new HealthResponse("bookings", "Healthy"), health);
    }
}
