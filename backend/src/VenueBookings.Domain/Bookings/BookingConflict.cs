using System.Globalization;

namespace VenueBookings.Domain.Bookings;

/// <summary>
/// Why a valid request still cannot be applied to a booking: the room is taken, or its status does not allow it.
/// </summary>
public sealed record BookingConflict(string Message)
{
    public static BookingConflict Clash(Booking clashing, Guid viewerId)
    {
        var reserved = $"{clashing.Room.Name} is reserved {clashing.Slot}";
        return clashing.CoordinatorId == viewerId
            ? new BookingConflict($"{reserved} (your booking \"{clashing.EventName}\").")
            : new BookingConflict($"{reserved}.");
    }

    public static BookingConflict ReadOnly(BookingStatus status) =>
        new($"{status} bookings can't be changed.");

    public static BookingConflict Transition(BookingStatus from, BookingStatus to) =>
        new($"A {from} booking can't move to {to}.");

    public static BookingConflict NotEndedYet(TimeSlot slot) =>
        new(string.Create(
            CultureInfo.InvariantCulture,
            $"A booking can only be completed once it has ended ({slot.EndsAt:MMM, dd yyyy h:mm tt})."));

    public static BookingConflict OnlyLeadsAreDeleted(BookingStatus status) =>
        status.IsFinal
            ? new($"Only Lead bookings can be deleted; a {status} booking stays on record.")
            : new($"Only Lead bookings can be deleted; cancel this {status} booking instead.");
}
