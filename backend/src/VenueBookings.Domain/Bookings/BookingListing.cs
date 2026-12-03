namespace VenueBookings.Domain.Bookings;

/// <summary>
/// A coordinator's view of the bookings: their own with every detail, and the rooms other coordinators hold as reserved slots.
/// </summary>
public sealed record BookingListing(IReadOnlyList<Booking> Own, IReadOnlyList<ReservedSlot> Reserved);
