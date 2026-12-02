using VenueBookings.Infrastructure;

namespace VenueBookings.Identity.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructure(configuration);
        services.AddProblemDetails();
        services.AddOpenApi();
        return services;
    }
}
