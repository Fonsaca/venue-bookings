using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using VenueBookings.Application;
using VenueBookings.Application.Bookings;
using VenueBookings.Application.Rooms;
using VenueBookings.Infrastructure.Configuration;
using VenueBookings.TestSupport;
using VenueBookings.TestSupport.Bookings;
using VenueBookings.TestSupport.Rooms;

namespace VenueBookings.Bookings.Api.Tests;

public sealed class BookingsApiFactory : WebApplicationFactory<Program>
{
    public FakeBookingRepository Bookings { get; } = new();

    public FakeUnitOfWork UnitOfWork { get; } = new();

    public HttpClient CreateClientFor(Guid coordinatorId, TimeSpan? expiresIn = null)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(coordinatorId, expiresIn ?? TimeSpan.FromHours(1)));
        return client;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(RandomNumberGenerator.GetBytes(48)));
        builder.UseSetting("ConnectionStrings:VenueBookings", "Host=unused-in-unit-tests");
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<IRoomRepository>(new FakeRoomRepository());
            services.AddSingleton<IBookingRepository>(Bookings);
            services.AddSingleton<IRoomDayScheduleRepository>(Bookings);
            services.AddSingleton<IUnitOfWork>(UnitOfWork);
        });
    }

    private string TokenFor(Guid coordinatorId, TimeSpan expiresIn)
    {
        var jwt = Services.GetRequiredService<IOptions<JwtOptions>>().Value;
        var expires = DateTime.UtcNow.Add(expiresIn);
        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = expires.AddHours(-2),
            NotBefore = expires.AddHours(-2),
            Expires = expires,
            Subject = new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub, coordinatorId.ToString())]),
            SigningCredentials = new SigningCredentials(jwt.CreateSigningKey(), SecurityAlgorithms.HmacSha256),
        });
    }
}
