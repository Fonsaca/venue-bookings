extern alias BookingsApi;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using BookingsApi::VenueBookings.Bookings.Api.Bookings;
using BookingsApi::VenueBookings.Bookings.Api.Rooms;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;
using VenueBookings.Application.Bookings;
using VenueBookings.Application.Rooms;
using VenueBookings.Domain.Bookings;
using VenueBookings.Domain.Rooms;
using VenueBookings.Infrastructure.Configuration;
using VenueBookings.Infrastructure.Database.Bookings;
using VenueBookings.Infrastructure.Database.Rooms;
using VenueBookings.Infrastructure.Database.Users;
using VenueBookings.Infrastructure.Security;
using VenueBookings.TestSupport.Users;

namespace VenueBookings.Integration.Tests;

[Collection(PostgresCollection.Name)]
[Trait("Category", "Integration")]
public sealed class BookingsApiSmokeTests(PostgresFixture postgres)
{
    private static readonly JsonSerializerOptions _json = new(JsonSerializerOptions.Web) { Converters = { new JsonStringEnumConverter() } };

    private static CancellationToken _cancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_list_and_confirm_a_booking_against_the_real_database()
    {
        var signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        var coordinator = new UserBuilder().WithEmail($"smoke-{Guid.NewGuid():N}@venue.test").Build();
        var room = new Room(Guid.CreateVersion7(), $"Smoke {Guid.NewGuid():N}"[..30], 50);
        await using (var context = await postgres.CreateMigratedDbContextAsync(_cancellationToken))
        {
            new RoomRepository(context).Add(room);
            await new UserRepository(context).AddAsync(coordinator, _cancellationToken);
        }

        await using var factory = new WebApplicationFactory<BookingsApi::Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Jwt:SigningKey", signingKey);
            builder.UseSetting("ConnectionStrings:VenueBookings", postgres.ConnectionString);
        });
        using var client = factory.CreateClient();
        var jwt = new JwtOptions { SigningKey = signingKey, Issuer = "venue-bookings-identity", Audience = "venue-bookings" };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", new JwtTokenIssuer(Options.Create(jwt), TimeProvider.System).Issue(coordinator).Value);

        var rooms = await client.GetFromJsonAsync<RoomResponse[]>(new Uri("/api/rooms", UriKind.Relative), _cancellationToken);
        Assert.Contains(rooms!, listed => listed.Id == room.Id);

        var day = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(20);
        var created = await client.PostAsJsonAsync(
            "/api/bookings",
            new SaveBookingRequest("Smoke gala", "Ann Lee", null, room.Id, day, new TimeOnly(18, 0), new TimeOnly(22, 0), 40, null),
            _cancellationToken);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var booking = (await created.Content.ReadFromJsonAsync<BookingResponse>(_json, _cancellationToken))!;

        var listing = await client.GetFromJsonAsync<BookingListResponse>(
            new Uri($"/api/bookings?roomId={room.Id}&from={day:yyyy-MM-dd}&to={day:yyyy-MM-dd}", UriKind.Relative), _json, _cancellationToken);
        Assert.Equal([booking.Id], listing!.Bookings.Select(listed => listed.Id));

        var confirmed = await client.PutAsJsonAsync(
            $"/api/bookings/{booking.Id}/status", new ChangeBookingStatusRequest { Status = BookingStatus.Confirmed }, _json, _cancellationToken);
        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        Assert.Equal(BookingStatus.Confirmed, (await confirmed.Content.ReadFromJsonAsync<BookingResponse>(_json, _cancellationToken))!.Status);

        var stored = await client.GetFromJsonAsync<BookingResponse>(new Uri($"/api/bookings/{booking.Id}", UriKind.Relative), _json, _cancellationToken);
        Assert.Equal(BookingStatus.Confirmed, stored!.Status);
    }
}
