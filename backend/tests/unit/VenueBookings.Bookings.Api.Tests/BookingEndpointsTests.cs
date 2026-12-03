using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using VenueBookings.Application.Bookings;
using VenueBookings.Bookings.Api.Bookings;
using VenueBookings.Bookings.Api.Rooms;
using VenueBookings.Domain.Bookings;
using VenueBookings.TestSupport.Bookings;
using VenueBookings.TestSupport.Rooms;

namespace VenueBookings.Bookings.Api.Tests;

public sealed class BookingEndpointsTests : IClassFixture<BookingsApiFactory>
{
    private static readonly DateOnly _day = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30);
    private static readonly JsonSerializerOptions _json = new(JsonSerializerOptions.Web)
    {
        Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
    };

    private readonly BookingsApiFactory _factory;

    public BookingEndpointsTests(BookingsApiFactory factory)
    {
        _factory = factory;
        _factory.Bookings.Clear();
    }

    private static CancellationToken _cancellationToken => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("GET", "/api/bookings")]
    [InlineData("GET", "/api/bookings/0193a000-0000-7000-8000-000000000099")]
    [InlineData("POST", "/api/bookings")]
    [InlineData("PUT", "/api/bookings/0193a000-0000-7000-8000-000000000099")]
    [InlineData("PUT", "/api/bookings/0193a000-0000-7000-8000-000000000099/status")]
    [InlineData("DELETE", "/api/bookings/0193a000-0000-7000-8000-000000000099")]
    public async Task Every_booking_operation_refuses_anonymous_callers(string method, string url)
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), url);

        var response = await client.SendAsync(request, _cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task An_expired_token_is_refused()
    {
        using var client = _factory.CreateClientFor(TestCoordinators.Ava, TimeSpan.FromMinutes(-1));

        var response = await client.GetAsync(new Uri("/api/bookings", UriKind.Relative), _cancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Rooms_are_listed_without_a_token()
    {
        using var client = _factory.CreateClient();

        var rooms = await client.GetFromJsonAsync<RoomResponse[]>(new Uri("/api/rooms", UriKind.Relative), _cancellationToken);

        Assert.Equal(["Boardroom", "Garden Terrace", "Main Hall"], rooms!.Select(room => room.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Creating_returns_201_with_the_new_lead_and_its_location()
    {
        using var client = _factory.CreateClientFor(TestCoordinators.Ava);

        var response = await client.PostAsJsonAsync("/api/bookings", ValidRequest(), _cancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var booking = await response.Content.ReadFromJsonAsync<BookingResponse>(_json, _cancellationToken);
        Assert.Equal($"/api/bookings/{booking!.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal(BookingStatus.Lead, booking.Status);
        Assert.Equal("Main Hall", booking.RoomName);
        Assert.Contains("\"status\":\"Lead\"", await response.Content.ReadAsStringAsync(_cancellationToken), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Creating_with_invalid_fields_returns_every_field_error()
    {
        using var client = _factory.CreateClientFor(TestCoordinators.Ava);
        var request = ValidRequest() with { EventName = null, RoomId = Guid.NewGuid(), Start = new TimeOnly(10, 0), End = new TimeOnly(10, 20), Guests = 0 };

        var response = await client.PostAsJsonAsync("/api/bookings", request, _cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>(_cancellationToken);
        Assert.Equal(["end", "eventName", "guests", "roomId"], problem!.Errors.Keys.Order(StringComparer.Ordinal));
        Assert.Empty(_factory.Bookings.Bookings);
    }

    [Fact]
    public async Task A_guest_count_that_is_not_a_whole_number_is_a_bad_request()
    {
        using var client = _factory.CreateClientFor(TestCoordinators.Ava);
        using var body = new StringContent(
            $$"""{"eventName":"Gala","clientName":"Ann","roomId":"{{TestRooms.MainHall.Id}}","date":"{{_day:yyyy-MM-dd}}","start":"10:00","end":"12:00","guests":1.5}""",
            System.Text.Encoding.UTF8,
            "application/json");

        var response = await client.PostAsync(new Uri("/api/bookings", UriKind.Relative), body, _cancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(_factory.Bookings.Bookings);
    }

    [Fact]
    public async Task Only_the_owner_reads_a_booking_everyone_else_gets_404()
    {
        var bens = Booking(TestCoordinators.Ben, BookingStatus.Confirmed);
        var avas = Booking(TestCoordinators.Ava, BookingStatus.Lead);
        _factory.Bookings.With(bens, avas);
        using var client = _factory.CreateClientFor(TestCoordinators.Ava);

        var own = await client.GetAsync(new Uri($"/api/bookings/{avas.Id}", UriKind.Relative), _cancellationToken);
        var others = await client.GetAsync(new Uri($"/api/bookings/{bens.Id}", UriKind.Relative), _cancellationToken);
        var missing = await client.GetAsync(new Uri($"/api/bookings/{Guid.NewGuid()}", UriKind.Relative), _cancellationToken);

        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, others.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task The_list_shows_own_bookings_and_others_held_rooms_without_any_of_their_details()
    {
        var bensHeld = new BookingBuilder().OwnedBy(TestCoordinators.Ben).Named("Ben's secret gala").On(_day).From(14, 18)
            .WithStatus(BookingStatus.Tentative).Build();
        var bensLead = new BookingBuilder().OwnedBy(TestCoordinators.Ben).Named("Ben's lead").On(_day).Build();
        var avas = Booking(TestCoordinators.Ava, BookingStatus.Lead);
        _factory.Bookings.With(bensHeld, bensLead, avas);
        using var client = _factory.CreateClientFor(TestCoordinators.Ava);

        var response = await client.GetAsync(new Uri("/api/bookings", UriKind.Relative), _cancellationToken);

        var body = await response.Content.ReadAsStringAsync(_cancellationToken);
        var listing = JsonSerializer.Deserialize<BookingListResponse>(body, _json)!;
        Assert.Equal([avas.Id], listing.Bookings.Select(booking => booking.Id));
        Assert.Equal([new ReservedSlotResponse(TestRooms.MainHall.Id, "Main Hall", _day, new TimeOnly(14, 0), new TimeOnly(18, 0))], listing.ReservedSlots);
        Assert.DoesNotContain("Ben's", body, StringComparison.Ordinal);
        Assert.DoesNotContain(bensHeld.Id.ToString(), body, StringComparison.Ordinal);
        Assert.DoesNotContain(TestCoordinators.Ben.ToString(), body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_list_filters_by_status_and_room_and_refuses_an_inverted_range()
    {
        var lead = Booking(TestCoordinators.Ava, BookingStatus.Lead);
        var confirmed = new BookingBuilder().OwnedBy(TestCoordinators.Ava).On(_day).InRoom(TestRooms.Boardroom).From(8, 9)
            .WithStatus(BookingStatus.Confirmed).Build();
        _factory.Bookings.With(lead, confirmed);
        using var client = _factory.CreateClientFor(TestCoordinators.Ava);

        var filtered = await client.GetFromJsonAsync<BookingListResponse>(
            new Uri($"/api/bookings?status=Confirmed&status=Tentative&roomId={TestRooms.Boardroom.Id}", UriKind.Relative), _json, _cancellationToken);
        var inverted = await client.GetAsync(new Uri($"/api/bookings?from={_day:yyyy-MM-dd}&to={_day.AddDays(-1):yyyy-MM-dd}", UriKind.Relative), _cancellationToken);

        Assert.Equal([confirmed.Id], filtered!.Bookings.Select(booking => booking.Id));
        Assert.Equal(HttpStatusCode.BadRequest, inverted.StatusCode);
    }

    [Fact]
    public async Task Moving_a_held_booking_into_a_clash_answers_409_with_the_reserved_slot()
    {
        var bens = new BookingBuilder().OwnedBy(TestCoordinators.Ben).On(_day).From(10, 14).WithStatus(BookingStatus.Confirmed).Build();
        var avas = new BookingBuilder().OwnedBy(TestCoordinators.Ava).On(_day).From(15, 17).WithStatus(BookingStatus.Tentative).Build();
        _factory.Bookings.With(bens, avas);
        using var client = _factory.CreateClientFor(TestCoordinators.Ava);

        var response = await client.PutAsJsonAsync($"/api/bookings/{avas.Id}", ValidRequest() with { Start = new TimeOnly(13, 0), End = new TimeOnly(15, 0) }, _cancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(_cancellationToken);
        Assert.Equal("Main Hall is reserved 10:00 AM–2:00 PM.", problem!.Detail);
    }

    [Fact]
    public async Task Editing_saves_the_new_fields()
    {
        var avas = Booking(TestCoordinators.Ava, BookingStatus.Lead);
        _factory.Bookings.With(avas);
        using var client = _factory.CreateClientFor(TestCoordinators.Ava);

        var response = await client.PutAsJsonAsync($"/api/bookings/{avas.Id}", ValidRequest() with { Notes = "Vegan menu" }, _cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Vegan menu", (await response.Content.ReadFromJsonAsync<BookingResponse>(_json, _cancellationToken))!.Notes);
    }

    [Fact]
    public async Task Someone_elses_booking_cannot_be_edited_moved_or_deleted()
    {
        var bens = Booking(TestCoordinators.Ben, BookingStatus.Tentative);
        _factory.Bookings.With(bens);
        using var client = _factory.CreateClientFor(TestCoordinators.Ava);

        var edit = await client.PutAsJsonAsync($"/api/bookings/{bens.Id}", ValidRequest(), _cancellationToken);
        var status = await client.PutAsJsonAsync($"/api/bookings/{bens.Id}/status", new ChangeBookingStatusRequest { Status = BookingStatus.Cancelled }, _json, _cancellationToken);
        var delete = await client.DeleteAsync(new Uri($"/api/bookings/{bens.Id}", UriKind.Relative), _cancellationToken);

        Assert.Equal([HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.NotFound], [edit.StatusCode, status.StatusCode, delete.StatusCode]);
        Assert.Equal(BookingStatus.Tentative, bens.Status);
    }

    [Fact]
    public async Task Status_moves_forward_and_a_step_back_answers_409()
    {
        var avas = Booking(TestCoordinators.Ava, BookingStatus.Lead);
        _factory.Bookings.With(avas);
        using var client = _factory.CreateClientFor(TestCoordinators.Ava);

        var confirmed = await ChangeStatusAsync(client, avas.Id, "Confirmed");
        var back = await ChangeStatusAsync(client, avas.Id, "Tentative");
        var unknown = await ChangeStatusAsync(client, avas.Id, "Archived");

        Assert.Equal(HttpStatusCode.OK, confirmed.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, back.StatusCode);
        Assert.Equal("A Confirmed booking can't move to Tentative.", (await back.Content.ReadFromJsonAsync<ProblemDetails>(_cancellationToken))!.Detail);
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Equal(BookingStatus.Confirmed, avas.Status);
    }

    [Theory]
    [InlineData(BookingStatus.Completed)]
    [InlineData(BookingStatus.Cancelled)]
    public async Task A_final_booking_is_read_only_through_the_api(BookingStatus status)
    {
        var avas = Booking(TestCoordinators.Ava, status);
        _factory.Bookings.With(avas);
        using var client = _factory.CreateClientFor(TestCoordinators.Ava);

        var edit = await client.PutAsJsonAsync($"/api/bookings/{avas.Id}", ValidRequest() with { Notes = "Late change" }, _cancellationToken);
        var cancel = await ChangeStatusAsync(client, avas.Id, "Cancelled");

        Assert.Equal(HttpStatusCode.Conflict, edit.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, cancel.StatusCode);
        Assert.Null(avas.Notes);
    }

    [Fact]
    public async Task Deleting_removes_a_lead_and_refuses_a_confirmed_booking()
    {
        var lead = Booking(TestCoordinators.Ava, BookingStatus.Lead);
        var confirmed = new BookingBuilder().OwnedBy(TestCoordinators.Ava).On(_day).From(15, 17).WithStatus(BookingStatus.Confirmed).Build();
        _factory.Bookings.With(lead, confirmed);
        using var client = _factory.CreateClientFor(TestCoordinators.Ava);

        var deleted = await client.DeleteAsync(new Uri($"/api/bookings/{lead.Id}", UriKind.Relative), _cancellationToken);
        var refused = await client.DeleteAsync(new Uri($"/api/bookings/{confirmed.Id}", UriKind.Relative), _cancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal([confirmed], _factory.Bookings.Bookings);
    }

    private static Booking Booking(Guid coordinatorId, BookingStatus status) =>
        new BookingBuilder().OwnedBy(coordinatorId).On(_day).From(10, 14).WithStatus(status).Build();

    private static SaveBookingRequest ValidRequest() => new(
        "Harper wedding",
        "Olivia Harper",
        "olivia.harper@example.com",
        TestRooms.MainHall.Id,
        _day,
        new TimeOnly(10, 0),
        new TimeOnly(14, 0),
        120,
        null);

    private static Task<HttpResponseMessage> ChangeStatusAsync(HttpClient client, Guid bookingId, string status) =>
        client.PutAsync(
            new Uri($"/api/bookings/{bookingId}/status", UriKind.Relative),
            new StringContent($$"""{"status":"{{status}}"}""", System.Text.Encoding.UTF8, "application/json"),
            _cancellationToken);
}
