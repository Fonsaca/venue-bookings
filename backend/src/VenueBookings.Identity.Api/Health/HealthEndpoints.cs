namespace VenueBookings.Identity.Api.Health;

public static class HealthEndpoints
{
    public const string ServiceName = "identity";

    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/identity/health", () => TypedResults.Ok(new HealthResponse(ServiceName, "Healthy")))
            .WithName("GetIdentityHealth")
            .WithTags("Health")
            .WithSummary("Tells whether the Identity API is up. Anonymous; does not touch the database.")
            .AllowAnonymous();

        return endpoints;
    }
}
