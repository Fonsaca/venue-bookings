using Microsoft.Extensions.Time.Testing;
using VenueBookings.Application.Bookings;
using VenueBookings.Domain;
using VenueBookings.Domain.Bookings;
using VenueBookings.TestSupport;
using VenueBookings.TestSupport.Bookings;
using VenueBookings.TestSupport.Rooms;

namespace VenueBookings.Application.Tests.Bookings;

public sealed class BookingServiceTests
{
    private static readonly TimeZoneInfo _newYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

    private readonly FakeBookingRepository _bookings = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 3, 1, 14, 0, 0, TimeSpan.Zero));
    private readonly BookingService _service;

    public BookingServiceTests() =>
        _service = new BookingService(new FakeRoomRepository(), _bookings, _bookings, _unitOfWork, new VenueClock(_time, _newYork), _time);

    private static CancellationToken _cancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Creating_saves_a_new_lead_owned_by_the_coordinator()
    {
        var result = await _service.CreateAsync(ValidRequest(), TestCoordinators.Ava, _cancellationToken);

        Assert.True(result.Succeeded);
        Assert.Equal(BookingStatus.Lead, result.Booking.Status);
        Assert.Equal(TestCoordinators.Ava, result.Booking.CoordinatorId);
        Assert.Equal(_time.GetUtcNow(), result.Booking.CreatedAt);
        Assert.Equal([result.Booking], _bookings.Bookings);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Invalid_input_saves_nothing_and_reports_every_field()
    {
        var request = ValidRequest() with { EventName = "", RoomId = Guid.NewGuid(), Guests = 0 };

        var result = await _service.CreateAsync(request, TestCoordinators.Ava, _cancellationToken);

        Assert.False(result.Succeeded);
        Assert.Equal(["eventName", "guests", "roomId"], result.Errors.ToDictionary().Keys.Order(StringComparer.Ordinal));
        Assert.Empty(_bookings.Bookings);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task The_past_check_uses_the_venue_clock_not_the_server_clock()
    {
        _time.SetLocalTimeZone(TimeZoneInfo.FindSystemTimeZoneById("Asia/Tokyo"));
        _time.SetUtcNow(new DateTimeOffset(2026, 3, 14, 2, 0, 0, TimeSpan.Zero));
        var lateEveningInNewYork = ValidRequest() with { Date = new DateOnly(2026, 3, 13), Start = new TimeOnly(23, 0), End = new TimeOnly(23, 45) };

        var result = await _service.CreateAsync(lateEveningInNewYork, TestCoordinators.Ava, _cancellationToken);

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task Someone_elses_booking_is_not_found_and_nothing_changes()
    {
        var bens = new BookingBuilder().OwnedBy(TestCoordinators.Ben).WithStatus(BookingStatus.Confirmed).Build();
        _bookings.With(bens);

        Assert.Null(await _service.FindAsync(bens.Id, TestCoordinators.Ava, _cancellationToken));
        Assert.True((await _service.UpdateAsync(bens.Id, ValidRequest(), TestCoordinators.Ava, _cancellationToken)).NotFound);
        Assert.True((await _service.ChangeStatusAsync(bens.Id, Status(BookingStatus.Cancelled), TestCoordinators.Ava, _cancellationToken)).NotFound);
        Assert.True((await _service.DeleteAsync(bens.Id, TestCoordinators.Ava, _cancellationToken)).NotFound);
        Assert.Equal(BookingStatus.Confirmed, bens.Status);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Editing_saves_and_commits_the_change()
    {
        var mine = new BookingBuilder().Build();
        _bookings.With(mine);

        var result = await _service.UpdateAsync(mine.Id, ValidRequest() with { Notes = "Vegan menu", Guests = 150 }, TestCoordinators.Ava, _cancellationToken);

        Assert.True(result.Succeeded);
        Assert.Equal("Vegan menu", mine.Notes);
        Assert.Equal([mine], _bookings.Updated);
        Assert.Equal(150, mine.Guests);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Moving_a_held_booking_into_a_clash_is_refused_and_nothing_is_saved()
    {
        var bens = new BookingBuilder().OwnedBy(TestCoordinators.Ben).From(10, 14).WithStatus(BookingStatus.Confirmed).Build();
        var mine = new BookingBuilder().From(15, 17).WithStatus(BookingStatus.Tentative).Build();
        _bookings.With(bens, mine);

        var result = await _service.UpdateAsync(mine.Id, ValidRequest() with { Start = new TimeOnly(13, 0), End = new TimeOnly(15, 0) }, TestCoordinators.Ava, _cancellationToken);

        Assert.Equal("Main Hall is reserved 10:00 AM–2:00 PM.", result.Conflict?.Message);
        Assert.Equal(new TimeOnly(15, 0), mine.Slot.Start);
        Assert.Empty(_bookings.Updated);
        Assert.Equal(0, _unitOfWork.Commits);
        Assert.Equal(1, _unitOfWork.Rollbacks);
    }

    [Fact]
    public async Task Promoting_into_a_clash_is_refused_and_nothing_is_saved()
    {
        var bens = new BookingBuilder().OwnedBy(TestCoordinators.Ben).From(10, 14).WithStatus(BookingStatus.Confirmed).Build();
        var lead = new BookingBuilder().From(13, 15).Build();
        _bookings.With(bens, lead);

        var result = await _service.ChangeStatusAsync(lead.Id, Status(BookingStatus.Tentative), TestCoordinators.Ava, _cancellationToken);

        Assert.Equal("Main Hall is reserved 10:00 AM–2:00 PM.", result.Conflict?.Message);
        Assert.Equal(BookingStatus.Lead, lead.Status);
        Assert.Empty(_bookings.Updated);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Promoting_a_free_slot_saves_and_commits()
    {
        var lead = new BookingBuilder().Build();
        _bookings.With(lead);

        var result = await _service.ChangeStatusAsync(lead.Id, Status(BookingStatus.Confirmed), TestCoordinators.Ava, _cancellationToken);

        Assert.True(result.Succeeded);
        Assert.Equal(BookingStatus.Confirmed, lead.Status);
        Assert.Equal([lead], _bookings.Updated);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task Deleting_removes_a_lead_and_refuses_any_other_status()
    {
        var lead = new BookingBuilder().Build();
        var confirmed = new BookingBuilder().WithStatus(BookingStatus.Confirmed).Build();
        _bookings.With(lead, confirmed);

        var deleted = await _service.DeleteAsync(lead.Id, TestCoordinators.Ava, _cancellationToken);
        var refused = await _service.DeleteAsync(confirmed.Id, TestCoordinators.Ava, _cancellationToken);

        Assert.True(deleted.Succeeded);
        Assert.NotNull(refused.Conflict);
        Assert.Equal([confirmed], _bookings.Bookings);
        Assert.Equal(1, _unitOfWork.Commits);
    }

    [Fact]
    public async Task The_list_starts_at_the_venues_today_and_splits_own_bookings_from_reserved_slots()
    {
        _time.SetUtcNow(new DateTimeOffset(2026, 3, 14, 3, 30, 0, TimeSpan.Zero));
        var venueToday = new DateOnly(2026, 3, 13);
        var mine = new BookingBuilder().On(venueToday).Build();
        var bens = new BookingBuilder().OwnedBy(TestCoordinators.Ben).On(venueToday).WithStatus(BookingStatus.Confirmed).Build();
        var yesterday = new BookingBuilder().On(venueToday.AddDays(-1)).Build();
        _bookings.With(mine, bens, yesterday);

        var listing = await _service.ListAsync(new ListBookingsRequest(null, null, null, null), TestCoordinators.Ava, _cancellationToken);

        Assert.True(listing.IsValid);
        Assert.Equal([mine], listing.Value.Own);
        Assert.Equal([bens.ReservedSlot], listing.Value.Reserved);
    }

    private static SaveBookingRequest ValidRequest() => new(
        "Harper wedding",
        "Olivia Harper",
        "olivia.harper@example.com",
        TestRooms.MainHall.Id,
        BookingBuilder.Day,
        new TimeOnly(10, 0),
        new TimeOnly(14, 0),
        120,
        null);

    private static ChangeBookingStatusRequest Status(BookingStatus status) => new() { Status = status };
}
