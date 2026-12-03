using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VenueBookings.Application.Users;
using VenueBookings.TestSupport.Users;

namespace VenueBookings.Identity.Api.Tests;

public sealed class IdentityApiFactory : WebApplicationFactory<Program>
{
    public FakeUserRepository Users { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
        builder.UseSetting("ConnectionStrings:VenueBookings", "Host=unused-in-unit-tests");
        builder.ConfigureTestServices(services => services.AddSingleton<IUserRepository>(Users));
    }
}
