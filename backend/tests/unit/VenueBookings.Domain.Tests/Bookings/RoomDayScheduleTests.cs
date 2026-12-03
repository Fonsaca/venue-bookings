using VenueBookings.Domain.Bookings;
using VenueBookings.TestSupport.Bookings;
using VenueBookings.TestSupport.Rooms;

namespace VenueBookings.Domain.Tests.Bookings;

public sealed class RoomDayScheduleTests
{
    private static readonly DateTime _now = BookingBuilder.Now;

    [Theory]
    [InlineData(BookingStatus.Tentative)]
    [InlineData(BookingStatus.Confirmed)]
    public void Promoting_into_another_coordinators_held_slot_is_refused_without_naming_their_event(BookingStatus target)
    {
        var held = new BookingBuilder().OwnedBy(TestCoordinators.Ben).Named("Ben's gala").From(10, 14).WithStatus(BookingStatus.Confirmed).Build();
        var lead = new BookingBuilder().From(13, 15).Build();

        var conflict = Schedule(held, lead).ChangeStatus(lead, target, _now);

        Assert.Equal("Main Hall is reserved 10:00 AM–2:00 PM.", conflict?.Message);
        Assert.Equal(BookingStatus.Lead, lead.Status);
    }

    [Fact]
    public void A_clash_with_the_coordinators_own_booking_names_the_event()
    {
        var held = new BookingBuilder().Named("Harper wedding").From(10, 14).WithStatus(BookingStatus.Tentative).Build();
        var lead = new BookingBuilder().From(12, 16).Build();

        var conflict = Schedule(held, lead).ChangeStatus(lead, BookingStatus.Tentative, _now);

        Assert.Equal("Main Hall is reserved 10:00 AM–2:00 PM (your booking \"Harper wedding\").", conflict?.Message);
    }

    [Fact]
    public void The_earliest_clashing_booking_is_named()
    {
        var later = new BookingBuilder().OwnedBy(TestCoordinators.Ben).From(15, 17).WithStatus(BookingStatus.Confirmed).Build();
        var earlier = new BookingBuilder().OwnedBy(TestCoordinators.Ben).From(10, 12).WithStatus(BookingStatus.Confirmed).Build();
        var lead = new BookingBuilder().From(11, 16).Build();

        var conflict = Schedule(later, earlier, lead).ChangeStatus(lead, BookingStatus.Confirmed, _now);

        Assert.Equal("Main Hall is reserved 10:00 AM–12:00 PM.", conflict?.Message);
    }

    [Fact]
    public void Back_to_back_bookings_can_both_hold_the_room()
    {
        var held = new BookingBuilder().From(10, 14).WithStatus(BookingStatus.Confirmed).Build();
        var lead = new BookingBuilder().From(14, 16).Build();

        var conflict = Schedule(held, lead).ChangeStatus(lead, BookingStatus.Confirmed, _now);

        Assert.Null(conflict);
        Assert.Equal(BookingStatus.Confirmed, lead.Status);
    }

    [Theory]
    [InlineData(BookingStatus.Lead)]
    [InlineData(BookingStatus.Completed)]
    [InlineData(BookingStatus.Cancelled)]
    public void Bookings_that_do_not_hold_the_room_never_block_it(BookingStatus status)
    {
        var other = new BookingBuilder().OwnedBy(TestCoordinators.Ben).From(10, 14).WithStatus(status).Build();
        var lead = new BookingBuilder().From(10, 14).Build();

        Assert.Null(Schedule(other, lead).ChangeStatus(lead, BookingStatus.Tentative, _now));
    }

    [Fact]
    public void A_lead_may_overlap_a_held_booking_while_it_stays_a_lead()
    {
        var held = new BookingBuilder().OwnedBy(TestCoordinators.Ben).From(10, 14).WithStatus(BookingStatus.Confirmed).Build();
        var lead = new BookingBuilder().From(9, 11).Build();
        var form = new BookingFormBuilder().From(11, 13).WithNotes("Moved").BuildForChangeOf(lead);

        var conflict = Schedule(held, lead).Reschedule(lead, form);

        Assert.Null(conflict);
        Assert.Equal(new TimeOnly(11, 0), lead.Slot.Start);
    }

    [Fact]
    public void Moving_a_held_booking_into_a_clash_is_refused_and_leaves_it_unchanged()
    {
        var other = new BookingBuilder().OwnedBy(TestCoordinators.Ben).From(10, 14).WithStatus(BookingStatus.Confirmed).Build();
        var mine = new BookingBuilder().From(15, 17).WithStatus(BookingStatus.Tentative).Build();
        var form = new BookingFormBuilder().From(13, 15).BuildForChangeOf(mine);

        var conflict = Schedule(other, mine).Reschedule(mine, form);

        Assert.Equal("Main Hall is reserved 10:00 AM–2:00 PM.", conflict?.Message);
        Assert.Equal(new TimeOnly(15, 0), mine.Slot.Start);
    }

    [Fact]
    public void Moving_a_held_booking_to_another_room_checks_that_rooms_day()
    {
        var boardroomHeld = new BookingBuilder().OwnedBy(TestCoordinators.Ben).InRoom(TestRooms.Boardroom).From(10, 12)
            .WithStatus(BookingStatus.Confirmed).Build();
        var mine = new BookingBuilder().From(10, 12).WithStatus(BookingStatus.Confirmed).Build();
        var form = new BookingFormBuilder().InRoom(TestRooms.Boardroom).From(11, 13).BuildForChangeOf(mine);

        var conflict = new RoomDaySchedule(TestRooms.Boardroom, BookingBuilder.Day, [boardroomHeld]).Reschedule(mine, form);

        Assert.Equal("Boardroom is reserved 10:00 AM–12:00 PM.", conflict?.Message);
    }

    [Fact]
    public void A_held_booking_does_not_clash_with_itself_when_only_its_notes_change()
    {
        var mine = new BookingBuilder().From(10, 14).WithStatus(BookingStatus.Confirmed).Build();
        var form = new BookingFormBuilder().From(10, 14).WithNotes("Projector").BuildForChangeOf(mine);

        var conflict = Schedule(mine).Reschedule(mine, form);

        Assert.Null(conflict);
        Assert.Equal("Projector", mine.Notes);
    }

    [Theory]
    [InlineData(BookingStatus.Completed)]
    [InlineData(BookingStatus.Cancelled)]
    public void Final_bookings_cannot_be_edited(BookingStatus status)
    {
        var booking = new BookingBuilder().WithStatus(status).Build();
        var form = new BookingFormBuilder().WithNotes("Too late").BuildForChangeOf(booking);

        var conflict = Schedule(booking).Reschedule(booking, form);

        Assert.Equal($"{status} bookings can't be changed.", conflict?.Message);
        Assert.Null(booking.Notes);
    }

    [Fact]
    public void A_form_for_another_room_or_day_is_a_programming_error()
    {
        var booking = new BookingBuilder().Build();
        var form = new BookingFormBuilder().InRoom(TestRooms.Boardroom).BuildForChangeOf(booking);

        Assert.Throws<ArgumentException>(() => Schedule(booking).Reschedule(booking, form));
    }

    private static RoomDaySchedule Schedule(params Booking[] bookings) =>
        new(TestRooms.MainHall, BookingBuilder.Day, bookings);
}
