using VenueBookings.Domain.Bookings;
using VenueBookings.TestSupport.Bookings;
using VenueBookings.TestSupport.Rooms;

namespace VenueBookings.Domain.Tests.Bookings;

public sealed class BookingListCriteriaTests
{
    private static readonly DateOnly _today = new(2026, 3, 10);

    [Fact]
    public void Without_filters_the_list_shows_every_own_booking_from_today_in_date_start_and_creation_order()
    {
        var yesterday = Own().On(_today.AddDays(-1)).Build();
        var laterSameStart = Own().On(_today).From(10, 12).CreatedAt(new DateTimeOffset(2026, 3, 2, 0, 0, 0, TimeSpan.Zero)).Build();
        var firstSameStart = Own().On(_today).From(10, 12).CreatedAt(new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero)).Build();
        var earlierStart = Own().On(_today).From(8, 9).WithStatus(BookingStatus.Cancelled).Build();
        var tomorrow = Own().On(_today.AddDays(1)).From(7, 8).Build();

        var listing = Criteria().Arrange([tomorrow, laterSameStart, yesterday, firstSameStart, earlierStart]);

        Assert.Equal([earlierStart, firstSameStart, laterSameStart, tomorrow], listing.Own);
    }

    [Fact]
    public void Others_bookings_appear_only_as_reserved_slots_when_they_hold_the_room()
    {
        var othersConfirmed = Others().WithStatus(BookingStatus.Confirmed).Build();
        var othersTentative = Others().From(16, 18).WithStatus(BookingStatus.Tentative).Build();
        var othersLead = Others().Build();
        var othersCancelled = Others().WithStatus(BookingStatus.Cancelled).Build();

        var listing = Criteria().Arrange([othersConfirmed, othersTentative, othersLead, othersCancelled]);

        Assert.Empty(listing.Own);
        Assert.Equal([othersConfirmed.ReservedSlot, othersTentative.ReservedSlot], listing.Reserved);
    }

    [Fact]
    public void A_status_filter_narrows_own_bookings_and_keeps_others_held_rooms_when_it_includes_a_holding_status()
    {
        var ownLead = Own().Build();
        var ownTentative = Own().WithStatus(BookingStatus.Tentative).Build();
        var othersConfirmed = Others().WithStatus(BookingStatus.Confirmed).Build();

        var listing = Criteria(status: [BookingStatus.Tentative]).Arrange([ownLead, ownTentative, othersConfirmed]);

        Assert.Equal([ownTentative], listing.Own);
        Assert.Equal([othersConfirmed.ReservedSlot], listing.Reserved);
    }

    [Fact]
    public void A_status_filter_without_holding_statuses_hides_others_bookings()
    {
        var ownLead = Own().Build();
        var othersConfirmed = Others().WithStatus(BookingStatus.Confirmed).Build();

        var listing = Criteria(status: [BookingStatus.Lead]).Arrange([ownLead, othersConfirmed]);

        Assert.Equal([ownLead], listing.Own);
        Assert.Empty(listing.Reserved);
    }

    [Fact]
    public void Room_and_date_range_filters_apply_to_own_and_others_bookings()
    {
        var inRange = Own().InRoom(TestRooms.Boardroom).On(_today.AddDays(2)).Build();
        var otherRoom = Own().InRoom(TestRooms.MainHall).On(_today.AddDays(2)).Build();
        var afterRange = Own().InRoom(TestRooms.Boardroom).On(_today.AddDays(5)).Build();
        var othersInRange = Others().InRoom(TestRooms.Boardroom).On(_today.AddDays(3)).WithStatus(BookingStatus.Confirmed).Build();
        var othersOtherRoom = Others().InRoom(TestRooms.GardenTerrace).On(_today.AddDays(3)).WithStatus(BookingStatus.Confirmed).Build();

        var listing = Criteria(roomId: TestRooms.Boardroom.Id, from: _today.AddDays(1), to: _today.AddDays(4))
            .Arrange([inRange, otherRoom, afterRange, othersInRange, othersOtherRoom]);

        Assert.Equal([inRange], listing.Own);
        Assert.Equal([othersInRange.ReservedSlot], listing.Reserved);
    }

    [Fact]
    public void A_range_that_matches_nothing_gives_an_empty_listing()
    {
        var listing = Criteria(from: _today.AddDays(30), to: _today.AddDays(31)).Arrange([Own().On(_today).Build()]);

        Assert.Empty(listing.Own);
        Assert.Empty(listing.Reserved);
    }

    [Fact]
    public void An_end_date_before_the_start_date_is_refused()
    {
        var criteria = BookingListCriteria.For(TestCoordinators.Ava, null, null, _today.AddDays(5), _today.AddDays(4), _today);

        Assert.Equal(["The end date must be on or after the start date."], criteria.Errors.ToDictionary()["to"]);
    }

    [Fact]
    public void A_date_range_may_look_back_before_today()
    {
        var lastWeek = Own().On(_today.AddDays(-7)).Build();

        var listing = Criteria(from: _today.AddDays(-10)).Arrange([lastWeek]);

        Assert.Equal([lastWeek], listing.Own);
    }

    private static BookingBuilder Own() => new BookingBuilder().OwnedBy(TestCoordinators.Ava).On(_today);

    private static BookingBuilder Others() => new BookingBuilder().OwnedBy(TestCoordinators.Ben).On(_today);

    private static BookingListCriteria Criteria(
        BookingStatus[]? status = null,
        Guid? roomId = null,
        DateOnly? from = null,
        DateOnly? to = null) =>
        BookingListCriteria.For(TestCoordinators.Ava, status, roomId, from, to, _today).Value
        ?? throw new InvalidOperationException("Invalid criteria.");
}
