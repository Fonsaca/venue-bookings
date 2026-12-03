using System.Security.Cryptography;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Options;

namespace VenueBookings.Identity.Api.Tests;

public sealed class StartupConfigurationTests
{
    [Theory]
    [InlineData("Jwt:SigningKey", "", "Jwt:SigningKey is required")]
    [InlineData("Jwt:SigningKey", "too-short-key", "at least 32 bytes")]
    [InlineData("Jwt:Issuer", "", "Jwt:Issuer is required")]
    [InlineData("Jwt:Audience", "", "Jwt:Audience is required")]
    [InlineData("Venue:TimeZone", "", "Venue:TimeZone is required")]
    [InlineData("Venue:TimeZone", "Mars/Olympus_Mons", "is not a known time zone")]
    public void Api_refuses_to_start_with_invalid_configuration(string key, string value, string expectedMessage)
    {
        using var services = BuildServices(key, value);

        var error = Assert.Throws<OptionsValidationException>(() => services.GetRequiredService<IStartupValidator>().Validate());

        Assert.Contains(expectedMessage, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Api_starts_with_valid_configuration()
    {
        using var services = BuildServices();

        services.GetRequiredService<IStartupValidator>().Validate();
    }

    [Fact]
    public void Api_refuses_to_start_without_a_database_connection_string()
    {
        var error = Assert.Throws<InvalidOperationException>(() => BuildServices("ConnectionStrings:VenueBookings", ""));

        Assert.Contains("ConnectionStrings:VenueBookings is required", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Malformed_requests_are_answered_with_400_even_in_development()
    {
        var services = new ServiceCollection()
            .AddSingleton<IHostEnvironment>(new HostingEnvironment { EnvironmentName = Environments.Development })
            .AddRouting();

        using var provider = BuildServices(services: services);

        Assert.False(provider.GetRequiredService<IOptions<RouteHandlerOptions>>().Value.ThrowOnBadRequest);
    }

    private static ServiceProvider BuildServices(string? key = null, string? value = null, IServiceCollection? services = null)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:VenueBookings"] = "Host=unused-in-unit-tests",
            ["Jwt:SigningKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)),
            ["Jwt:Issuer"] = "venue-bookings-identity",
            ["Jwt:Audience"] = "venue-bookings",
            ["Venue:TimeZone"] = "America/New_York",
        };
        if (key is not null)
        {
            settings[key] = value;
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return (services ?? new ServiceCollection()).AddIdentityApi(configuration).BuildServiceProvider();
    }
}
