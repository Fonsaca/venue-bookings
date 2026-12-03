using VenueBookings.Domain.Bookings;

namespace VenueBookings.Bookings.Api.Bookings;

public sealed record BookingListResponse(IReadOnlyList<BookingResponse> Bookings, IReadOnlyList<ReservedSlotResponse> ReservedSlots)
{
    public static BookingListResponse From(BookingListing listing, DateTime now) =>
        new(
            [.. listing.Own.Select(booking => BookingResponse.From(booking, now))],
            [.. listing.Reserved.Select(ReservedSlotResponse.From)]);
}
