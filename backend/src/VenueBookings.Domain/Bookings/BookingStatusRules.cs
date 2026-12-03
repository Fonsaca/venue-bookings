namespace VenueBookings.Domain.Bookings;

/// <summary>
/// What each booking status means for the room and which status it may move to next.
/// </summary>
public static class BookingStatusRules
{
    public static IReadOnlyList<BookingStatus> HoldingTheRoom { get; } =
        [.. Enum.GetValues<BookingStatus>().Where(status => status.HoldsRoom)];

    extension(BookingStatus status)
    {
        public bool HoldsRoom => status is BookingStatus.Tentative or BookingStatus.Confirmed;

        public bool IsFinal => status is BookingStatus.Completed or BookingStatus.Cancelled;

        public bool CanMoveTo(BookingStatus target) =>
            !status.IsFinal && (target == BookingStatus.Cancelled || target > status);

        public IReadOnlyList<BookingStatus> NextStatuses =>
            [.. Enum.GetValues<BookingStatus>().Where(target => status.CanMoveTo(target))];
    }
}
