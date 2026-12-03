using VenueBookings.Domain.Bookings;
using VenueBookings.TestSupport.Bookings;
using VenueBookings.TestSupport.Rooms;

namespace VenueBookings.Domain.Tests.Bookings;

public sealed class BookingVisibilityTests
{
    [Theory]
    [InlineData(BookingStatus.Lead)]
    [InlineData(BookingStatus.Confirmed)]
    [InlineData(BookingStatus.Cancelled)]
    public void The_coordinator_who_owns_a_booking_sees_its_details(BookingStatus status) =>
        Assert.Equal(BookingVisibility.Details, new BookingBuilder().WithStatus(status).Build().ViewFor(TestCoordinators.Ava));

    [Theory]
    [InlineData(BookingStatus.Tentative)]
    [InlineData(BookingStatus.Confirmed)]
    public void Others_see_only_that_a_held_room_is_reserved(BookingStatus status) =>
        Assert.Equal(BookingVisibility.Reserved, new BookingBuilder().WithStatus(status).Build().ViewFor(TestCoordinators.Ben));

    [Theory]
    [InlineData(BookingStatus.Lead)]
    [InlineData(BookingStatus.Completed)]
    [InlineData(BookingStatus.Cancelled)]
    public void Others_do_not_see_bookings_that_do_not_hold_the_room(BookingStatus status) =>
        Assert.Equal(BookingVisibility.Hidden, new BookingBuilder().WithStatus(status).Build().ViewFor(TestCoordinators.Ben));

    [Fact]
    public void A_reserved_slot_carries_only_the_room_and_the_time()
    {
        var booking = new BookingBuilder().From(10, 14).WithStatus(BookingStatus.Confirmed).Build();

        Assert.Equal(new ReservedSlot(TestRooms.MainHall, booking.Slot), booking.ReservedSlot);
        Assert.Equal(["Room", "Slot"], typeof(ReservedSlot).GetProperties().Select(property => property.Name).Order(StringComparer.Ordinal));
    }
}
