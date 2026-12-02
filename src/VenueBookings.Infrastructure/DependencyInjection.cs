using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VenueBookings.Infrastructure.Configuration;

namespace VenueBookings.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<VenueOptions>, VenueOptionsValidator>();
        services.AddOptions<VenueOptions>()
            .Bind(configuration.GetSection(VenueOptions.SectionName))
            .ValidateOnStart();

        return services;
    }
}
