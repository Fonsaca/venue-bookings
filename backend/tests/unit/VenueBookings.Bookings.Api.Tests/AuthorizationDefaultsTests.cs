using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace VenueBookings.Bookings.Api.Tests;

public sealed class AuthorizationDefaultsTests(BookingsApiFactory factory) : IClassFixture<BookingsApiFactory>
{
    [Fact]
    public void Only_health_and_the_room_list_are_open_without_a_token()
    {
        using var client = factory.CreateClient();
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>();

        var anonymous = endpoints
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null)
            .Select(endpoint => endpoint.RoutePattern.RawText);

        Assert.Equal(["/api/bookings/health", "/api/rooms"], anonymous.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Every_other_endpoint_requires_a_logged_in_user_by_default()
    {
        using var client = factory.CreateClient();
        var fallback = await factory.Services.GetRequiredService<IAuthorizationPolicyProvider>().GetFallbackPolicyAsync();

        Assert.NotNull(fallback);
        Assert.Contains(fallback.Requirements, requirement => requirement is DenyAnonymousAuthorizationRequirement);
    }
}
