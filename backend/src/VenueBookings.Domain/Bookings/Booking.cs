using VenueBookings.Domain.Rooms;
using VenueBookings.Domain.Users;

namespace VenueBookings.Domain.Bookings;

/// <summary>
/// An event a coordinator books in one of the venue's rooms, followed from the first request to the finished or cancelled event;
/// only its coordinator sees its details.
/// </summary>
public sealed class Booking
{
    private Booking(
        Guid id,
        Guid coordinatorId,
        string eventName,
        string clientName,
        EmailAddress? clientEmail,
        Room room,
        TimeSlot slot,
        int guests,
        string? notes,
        BookingStatus status,
        DateTimeOffset createdAt)
    {
        Id = id;
        CoordinatorId = coordinatorId;
        EventName = eventName;
        ClientName = clientName;
        ClientEmail = clientEmail;
        Room = room;
        Slot = slot;
        Guests = guests;
        Notes = notes;
        Status = status;
        CreatedAt = createdAt;
    }

    public Guid Id { get; }

    public Guid CoordinatorId { get; }

    public string EventName { get; private set; }

    public string ClientName { get; private set; }

    public EmailAddress? ClientEmail { get; private set; }

    public Room Room { get; private set; }

    public TimeSlot Slot { get; private set; }

    public int Guests { get; private set; }

    public string? Notes { get; private set; }

    public BookingStatus Status { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public ReservedSlot ReservedSlot => new(Room, Slot);

    public static Booking Create(Guid coordinatorId, BookingForm form, DateTimeOffset createdAt) => new(
        Guid.CreateVersion7(),
        coordinatorId,
        form.EventName,
        form.ClientName,
        form.ClientEmail,
        form.Room,
        form.Slot,
        form.Guests,
        form.Notes,
        BookingStatus.Lead,
        createdAt);

    public static Booking Restore(
        Guid id,
        Guid coordinatorId,
        string eventName,
        string clientName,
        EmailAddress? clientEmail,
        Room room,
        TimeSlot slot,
        int guests,
        string? notes,
        BookingStatus status,
        DateTimeOffset createdAt) =>
        new(id, coordinatorId, eventName, clientName, clientEmail, room, slot, guests, notes, status, createdAt);

    public BookingVisibility ViewFor(Guid viewerId)
    {
        if (CoordinatorId == viewerId)
        {
            return BookingVisibility.Details;
        }

        return Status.HoldsRoom ? BookingVisibility.Reserved : BookingVisibility.Hidden;
    }

    public bool CanBeDeleted => Status == BookingStatus.Lead;

    public IReadOnlyList<BookingStatus> NextStatusesAt(DateTime now) =>
        [.. Status.NextStatuses.Where(status => status != BookingStatus.Completed || now >= Slot.EndsAt)];

    public BookingConflict? Delete() => CanBeDeleted ? null : BookingConflict.OnlyLeadsAreDeleted(Status);

    internal void Apply(BookingForm form)
    {
        EventName = form.EventName;
        ClientName = form.ClientName;
        ClientEmail = form.ClientEmail;
        Room = form.Room;
        Slot = form.Slot;
        Guests = form.Guests;
        Notes = form.Notes;
    }

    internal void MoveTo(BookingStatus status) => Status = status;
}
