using VenueBookings.Domain.Validation;

namespace VenueBookings.Domain.Bookings;

/// <summary>
/// Which bookings a coordinator's list shows: their own by the chosen filters and, of the others', only the ones holding a room,
/// in date and time order.
/// </summary>
public sealed class BookingListCriteria
{
    private BookingListCriteria(
        Guid viewerId,
        IReadOnlyList<BookingStatus> ownStatuses,
        IReadOnlyList<BookingStatus> othersStatuses,
        Guid? roomId,
        DateOnly from,
        DateOnly? to)
    {
        ViewerId = viewerId;
        OwnStatuses = ownStatuses;
        OthersStatuses = othersStatuses;
        RoomId = roomId;
        From = from;
        To = to;
    }

    public Guid ViewerId { get; }

    public IReadOnlyList<BookingStatus> OwnStatuses { get; }

    public IReadOnlyList<BookingStatus> OthersStatuses { get; }

    public Guid? RoomId { get; }

    public DateOnly From { get; }

    public DateOnly? To { get; }

    public static Validated<BookingListCriteria> For(
        Guid viewerId,
        IReadOnlyCollection<BookingStatus>? status,
        Guid? roomId,
        DateOnly? from,
        DateOnly? to,
        DateOnly today)
    {
        var start = from ?? today;
        if (to < start)
        {
            var errors = new FieldErrors();
            errors.Add(nameof(to), "The end date must be on or after the start date.");
            return new Validated<BookingListCriteria>(errors);
        }

        IReadOnlyList<BookingStatus> ownStatuses = status is null || status.Count == 0
            ? Enum.GetValues<BookingStatus>()
            : [.. status.Distinct()];
        IReadOnlyList<BookingStatus> othersStatuses = ownStatuses.Any(own => own.HoldsRoom)
            ? BookingStatusRules.HoldingTheRoom
            : [];

        return new Validated<BookingListCriteria>(
            new BookingListCriteria(viewerId, ownStatuses, othersStatuses, roomId, start, to));
    }

    public bool Matches(Booking booking) =>
        booking.Slot.Date >= From
        && (To is null || booking.Slot.Date <= To)
        && (RoomId is null || booking.Room.Id == RoomId)
        && (booking.CoordinatorId == ViewerId
            ? OwnStatuses.Contains(booking.Status)
            : OthersStatuses.Contains(booking.Status));

    public BookingListing Arrange(IEnumerable<Booking> bookings)
    {
        var shown = bookings
            .Where(Matches)
            .OrderBy(booking => booking.Slot.Date)
            .ThenBy(booking => booking.Slot.Start)
            .ThenBy(booking => booking.CreatedAt)
            .ToList();

        return new BookingListing(
            [.. shown.Where(booking => booking.ViewFor(ViewerId) == BookingVisibility.Details)],
            [.. shown.Where(booking => booking.ViewFor(ViewerId) == BookingVisibility.Reserved).Select(booking => booking.ReservedSlot)]);
    }
}
