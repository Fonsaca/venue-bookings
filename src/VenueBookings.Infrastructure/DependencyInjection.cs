using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VenueBookings.Domain;
using VenueBookings.Domain.Users;
using VenueBookings.Infrastructure.Configuration;
using VenueBookings.Infrastructure.Security;

namespace VenueBookings.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateOnStart();

        services.AddVenueClock(configuration);
        services.AddPasswordHashing();
        services.AddSingleton<ITokenIssuer, JwtTokenIssuer>();

        services.AddSingleton<IConfigureOptions<JwtBearerOptions>, JwtBearerOptionsSetup>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return services;
    }

    public static IServiceCollection AddVenueClock(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IValidateOptions<VenueOptions>, VenueOptionsValidator>();
        services.AddOptions<VenueOptions>()
            .Bind(configuration.GetSection(VenueOptions.SectionName))
            .ValidateOnStart();

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(provider => new VenueClock(
            provider.GetRequiredService<TimeProvider>(),
            TimeZoneInfo.FindSystemTimeZoneById(provider.GetRequiredService<IOptions<VenueOptions>>().Value.TimeZone)));
        return services;
    }

    public static IServiceCollection AddPasswordHashing(this IServiceCollection services) =>
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
}
