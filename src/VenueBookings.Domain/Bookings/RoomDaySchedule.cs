using VenueBookings.Domain.Rooms;

namespace VenueBookings.Domain.Bookings;

/// <summary>
/// One room on one day with the bookings in it: the only place that decides whether a booking may take the room at a given time.
/// </summary>
public sealed class RoomDaySchedule
{
    private readonly IReadOnlyList<Booking> _bookings;

    public RoomDaySchedule(Room room, DateOnly date, IReadOnlyList<Booking> bookings)
    {
        if (bookings.Any(booking => booking.Room.Id != room.Id || booking.Slot.Date != date))
        {
            throw new ArgumentException($"Every booking of the schedule must be in {room.Name} on {date:yyyy-MM-dd}.", nameof(bookings));
        }

        Room = room;
        Date = date;
        _bookings = bookings;
    }

    public Room Room { get; }

    public DateOnly Date { get; }

    public BookingConflict? Reschedule(Booking booking, BookingForm form)
    {
        if (form.Room.Id != Room.Id || form.Slot.Date != Date)
        {
            throw new ArgumentException("The form must move the booking into this schedule's room and day.", nameof(form));
        }

        if (booking.Status.IsFinal)
        {
            return BookingConflict.ReadOnly(booking.Status);
        }

        if (booking.Status.HoldsRoom && FirstClashWith(booking, form.Slot) is { } clashing)
        {
            return BookingConflict.Clash(clashing, booking.CoordinatorId);
        }

        booking.Apply(form);
        return null;
    }

    public BookingConflict? ChangeStatus(Booking booking, BookingStatus target, DateTime now)
    {
        if (booking.Room.Id != Room.Id || booking.Slot.Date != Date)
        {
            throw new ArgumentException("The booking is not in this schedule's room and day.", nameof(booking));
        }

        if (booking.Status.IsFinal)
        {
            return BookingConflict.ReadOnly(booking.Status);
        }

        if (!booking.Status.CanMoveTo(target))
        {
            return BookingConflict.Transition(booking.Status, target);
        }

        if (target == BookingStatus.Completed && now < booking.Slot.EndsAt)
        {
            return BookingConflict.NotEndedYet(booking.Slot);
        }

        if (target.HoldsRoom && FirstClashWith(booking, booking.Slot) is { } clashing)
        {
            return BookingConflict.Clash(clashing, booking.CoordinatorId);
        }

        booking.MoveTo(target);
        return null;
    }

    private Booking? FirstClashWith(Booking booking, TimeSlot slot) =>
        _bookings
            .Where(other => other.Id != booking.Id && other.Status.HoldsRoom && other.Slot.Overlaps(slot))
            .OrderBy(other => other.Slot.Start)
            .FirstOrDefault();
}
