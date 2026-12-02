using VenueBookings.Infrastructure;

namespace VenueBookings.Bookings.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddBookingsApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructure(configuration);
        services.AddProblemDetails();
        services.AddOpenApi();
        return services;
    }
}
