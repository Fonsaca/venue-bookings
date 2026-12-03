namespace VenueBookings.Bookings.Api.Health;

public static class HealthEndpoints
{
    public const string ServiceName = "bookings";

    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/bookings/health", () => TypedResults.Ok(new HealthResponse(ServiceName, "Healthy")))
            .WithName("GetBookingsHealth")
            .WithTags("Health")
            .WithSummary("Tells whether the Bookings API is up. Anonymous; does not touch the database.")
            .AllowAnonymous();

        return endpoints;
    }
}
