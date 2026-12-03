using VenueBookings.Application.Users;
using VenueBookings.Infrastructure;
using VenueBookings.Infrastructure.Database;

namespace VenueBookings.Identity.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructure(configuration);
        services.AddDatabase(configuration);
        services.AddScoped<IUserAccountService, UserAccountService>();
        services.PostConfigure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
        services.AddProblemDetails();
        services.AddOpenApi();
        return services;
    }
}
