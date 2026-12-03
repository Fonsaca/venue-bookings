using VenueBookings.Domain.Bookings;
using VenueBookings.TestSupport.Bookings;

namespace VenueBookings.Domain.Tests.Bookings;

public sealed class BookingStatusTests
{
    private static readonly DateTime _afterTheEvent = BookingBuilder.Day.ToDateTime(new TimeOnly(15, 0));

    [Theory]
    [InlineData(BookingStatus.Lead, BookingStatus.Tentative)]
    [InlineData(BookingStatus.Lead, BookingStatus.Confirmed)]
    [InlineData(BookingStatus.Lead, BookingStatus.Completed)]
    [InlineData(BookingStatus.Lead, BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Tentative, BookingStatus.Confirmed)]
    [InlineData(BookingStatus.Tentative, BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Confirmed, BookingStatus.Completed)]
    [InlineData(BookingStatus.Confirmed, BookingStatus.Cancelled)]
    public void Statuses_move_forward_with_skips_and_any_open_one_can_be_cancelled(BookingStatus from, BookingStatus to)
    {
        var booking = new BookingBuilder().WithStatus(from).Build();

        var conflict = Schedule(booking).ChangeStatus(booking, to, _afterTheEvent);

        Assert.Null(conflict);
        Assert.Equal(to, booking.Status);
    }

    [Theory]
    [InlineData(BookingStatus.Lead, BookingStatus.Lead)]
    [InlineData(BookingStatus.Tentative, BookingStatus.Lead)]
    [InlineData(BookingStatus.Confirmed, BookingStatus.Tentative)]
    [InlineData(BookingStatus.Confirmed, BookingStatus.Lead)]
    [InlineData(BookingStatus.Confirmed, BookingStatus.Confirmed)]
    public void Statuses_never_go_back(BookingStatus from, BookingStatus to)
    {
        var booking = new BookingBuilder().WithStatus(from).Build();

        var conflict = Schedule(booking).ChangeStatus(booking, to, _afterTheEvent);

        Assert.Equal($"A {from} booking can't move to {to}.", conflict?.Message);
        Assert.Equal(from, booking.Status);
    }

    [Theory]
    [InlineData(BookingStatus.Completed, BookingStatus.Cancelled)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.Confirmed)]
    [InlineData(BookingStatus.Cancelled, BookingStatus.Lead)]
    [InlineData(BookingStatus.Completed, BookingStatus.Confirmed)]
    public void Completed_and_cancelled_are_final(BookingStatus from, BookingStatus to)
    {
        var booking = new BookingBuilder().WithStatus(from).Build();

        var conflict = Schedule(booking).ChangeStatus(booking, to, _afterTheEvent);

        Assert.Equal($"{from} bookings can't be changed.", conflict?.Message);
    }

    [Theory]
    [InlineData(13, 59, false)]
    [InlineData(14, 0, true)]
    [InlineData(18, 0, true)]
    public void A_booking_is_completed_only_once_it_has_ended(int hour, int minute, bool accepted)
    {
        var booking = new BookingBuilder().From(10, 14).WithStatus(BookingStatus.Confirmed).Build();
        var now = BookingBuilder.Day.ToDateTime(new TimeOnly(hour, minute));

        var conflict = Schedule(booking).ChangeStatus(booking, BookingStatus.Completed, now);

        Assert.Equal(accepted, conflict is null);
        Assert.Equal(accepted ? BookingStatus.Completed : BookingStatus.Confirmed, booking.Status);
    }

    [Theory]
    [InlineData(BookingStatus.Lead, false)]
    [InlineData(BookingStatus.Tentative, true)]
    [InlineData(BookingStatus.Confirmed, true)]
    [InlineData(BookingStatus.Completed, false)]
    [InlineData(BookingStatus.Cancelled, false)]
    public void Only_tentative_and_confirmed_bookings_hold_the_room(BookingStatus status, bool holds)
    {
        Assert.Equal(holds, status.HoldsRoom);
        Assert.Equal(holds, BookingStatusRules.HoldingTheRoom.Contains(status));
    }

    public static TheoryData<BookingStatus, BookingStatus[]> NextStatusesOf => new()
    {
        { BookingStatus.Lead, [BookingStatus.Tentative, BookingStatus.Confirmed, BookingStatus.Completed, BookingStatus.Cancelled] },
        { BookingStatus.Tentative, [BookingStatus.Confirmed, BookingStatus.Completed, BookingStatus.Cancelled] },
        { BookingStatus.Confirmed, [BookingStatus.Completed, BookingStatus.Cancelled] },
        { BookingStatus.Completed, [] },
        { BookingStatus.Cancelled, [] },
    };

    [Theory]
    [MemberData(nameof(NextStatusesOf))]
    public void The_next_statuses_are_the_ones_a_booking_may_move_to(BookingStatus status, BookingStatus[] next) =>
        Assert.Equal(next, status.NextStatuses);

    [Theory]
    [InlineData(13, 59, false)]
    [InlineData(14, 0, true)]
    public void Completed_is_offered_only_once_the_booking_has_ended(int hour, int minute, bool offered)
    {
        var booking = new BookingBuilder().From(10, 14).WithStatus(BookingStatus.Confirmed).Build();

        var next = booking.NextStatusesAt(BookingBuilder.Day.ToDateTime(new TimeOnly(hour, minute)));

        Assert.Equal(offered, next.Contains(BookingStatus.Completed));
        Assert.Contains(BookingStatus.Cancelled, next);
    }

    [Fact]
    public void A_new_booking_starts_as_a_lead() => Assert.Equal(BookingStatus.Lead, new BookingBuilder().Build().Status);

    private static RoomDaySchedule Schedule(Booking booking) => new(booking.Room, booking.Slot.Date, [booking]);
}
