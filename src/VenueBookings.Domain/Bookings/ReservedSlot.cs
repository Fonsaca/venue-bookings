using VenueBookings.Domain.Rooms;

namespace VenueBookings.Domain.Bookings;

/// <summary>
/// What other coordinators may know about a booking that holds a room: which room and when, nothing about the event or the client.
/// </summary>
public sealed record ReservedSlot(Room Room, TimeSlot Slot);
