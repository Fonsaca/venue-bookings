using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VenueBookings.Domain.Users;
using VenueBookings.Infrastructure.Database.Users;

namespace VenueBookings.Infrastructure.Database;

public static class DependencyInjection
{
    public const string ConnectionStringName = "VenueBookings";

    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"ConnectionStrings:{ConnectionStringName} is required. Run setup.ps1 (or setup.sh) to configure it.");
        }

        services.AddDbContext<VenueBookingsDbContext>(options => options.UseVenueBookingsDatabase(connectionString));
        services.AddScoped<IUserRepository, UserRepository>();
        return services;
    }
}
