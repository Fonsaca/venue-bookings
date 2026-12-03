using System.Diagnostics.CodeAnalysis;
using VenueBookings.Domain.Bookings;
using VenueBookings.Domain.Validation;

namespace VenueBookings.Application.Bookings;

public sealed class BookingResult
{
    private BookingResult(Booking? booking, FieldErrors? errors, BookingConflict? conflict, bool notFound)
    {
        Booking = booking;
        Errors = errors ?? new FieldErrors();
        Conflict = conflict;
        NotFound = notFound;
    }

    public Booking? Booking { get; }

    public FieldErrors Errors { get; }

    public BookingConflict? Conflict { get; }

    public bool NotFound { get; }

    [MemberNotNullWhen(true, nameof(Booking))]
    public bool Succeeded => Booking is not null;

    public static BookingResult Saved(Booking booking) => new(booking, null, null, false);

    public static BookingResult Invalid(FieldErrors errors) => new(null, errors, null, false);

    public static BookingResult Refused(BookingConflict conflict) => new(null, null, conflict, false);

    public static BookingResult Missing() => new(null, null, null, true);
}
