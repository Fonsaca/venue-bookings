using VenueBookings.Domain.Rooms;
using VenueBookings.Domain.Users;
using VenueBookings.Domain.Validation;

namespace VenueBookings.Domain.Bookings;

/// <summary>
/// A booking's fields as the coordinator entered them, accepted only when all of them are valid together for the chosen room and
/// the venue's current time.
/// </summary>
public sealed class BookingForm
{
    public const int NameMaxLength = 100;
    public const int NotesMaxLength = 1000;

    private BookingForm(
        string eventName,
        string clientName,
        EmailAddress? clientEmail,
        Room room,
        TimeSlot slot,
        int guests,
        string? notes)
    {
        EventName = eventName;
        ClientName = clientName;
        ClientEmail = clientEmail;
        Room = room;
        Slot = slot;
        Guests = guests;
        Notes = notes;
    }

    public string EventName { get; }

    public string ClientName { get; }

    public EmailAddress? ClientEmail { get; }

    public Room Room { get; }

    public TimeSlot Slot { get; }

    public int Guests { get; }

    public string? Notes { get; }

    public static Validated<BookingForm> ForNewBooking(
        string? eventName,
        string? clientName,
        string? clientEmail,
        Guid? roomId,
        Room? room,
        DateOnly? date,
        TimeOnly? start,
        TimeOnly? end,
        int? guests,
        string? notes,
        DateTime now) =>
        Validate(eventName, clientName, clientEmail, roomId, room, date, start, end, guests, notes, now, unchangedSlot: null);

    public static Validated<BookingForm> ForChangeOf(
        Booking booking,
        string? eventName,
        string? clientName,
        string? clientEmail,
        Guid? roomId,
        Room? room,
        DateOnly? date,
        TimeOnly? start,
        TimeOnly? end,
        int? guests,
        string? notes,
        DateTime now) =>
        Validate(eventName, clientName, clientEmail, roomId, room, date, start, end, guests, notes, now, booking.Slot);

    private static Validated<BookingForm> Validate(
        string? eventName,
        string? clientName,
        string? clientEmail,
        Guid? roomId,
        Room? room,
        DateOnly? date,
        TimeOnly? start,
        TimeOnly? end,
        int? guests,
        string? notes,
        DateTime now,
        TimeSlot? unchangedSlot)
    {
        var errors = new FieldErrors();

        var trimmedEventName = RequiredName(eventName, nameof(eventName), "Event name", errors);
        var trimmedClientName = RequiredName(clientName, nameof(clientName), "Client name", errors);

        var trimmedClientEmail = (clientEmail ?? string.Empty).Trim();
        if (trimmedClientEmail.Length > 0)
        {
            EmailAddress.Validate(trimmedClientEmail, nameof(clientEmail), errors);
        }

        if (roomId is null)
        {
            errors.Add(nameof(roomId), "Room is required.");
        }
        else if (room is null || room.Id != roomId)
        {
            errors.Add(nameof(roomId), "Room is not one of the venue's rooms.");
        }

        var slot = TimeSlot.Validate(date, start, end, errors);
        if (slot is not null && slot != unchangedSlot && slot.StartsAt < now)
        {
            if (slot.Date < DateOnly.FromDateTime(now))
            {
                errors.Add(nameof(date), "Date can't be in the past.");
            }
            else
            {
                errors.Add(nameof(start), "Start time can't be in the past.");
            }
        }

        if (guests is null)
        {
            errors.Add(nameof(guests), "Guests is required.");
        }
        else if (guests < 1)
        {
            errors.Add(nameof(guests), "Guests must be at least 1.");
        }
        else if (room is not null && !room.Holds(guests.Value))
        {
            errors.Add(nameof(guests), $"{room.Name} holds up to {room.Capacity} guests.");
        }

        var trimmedNotes = (notes ?? string.Empty).Trim();
        if (trimmedNotes.Length > NotesMaxLength)
        {
            errors.Add(nameof(notes), $"Notes must have at most {NotesMaxLength} characters.");
        }

        if (!errors.IsEmpty)
        {
            return new Validated<BookingForm>(errors);
        }

        return new Validated<BookingForm>(new BookingForm(
            trimmedEventName,
            trimmedClientName,
            trimmedClientEmail.Length == 0 ? null : EmailAddress.Parse(trimmedClientEmail),
            room!,
            slot!,
            guests!.Value,
            trimmedNotes.Length == 0 ? null : trimmedNotes));
    }

    private static string RequiredName(string? text, string field, string label, FieldErrors errors)
    {
        var trimmed = (text ?? string.Empty).Trim();
        if (trimmed.Length == 0)
        {
            errors.Add(field, $"{label} is required.");
        }
        else if (trimmed.Length > NameMaxLength)
        {
            errors.Add(field, $"{label} must have at most {NameMaxLength} characters.");
        }

        return trimmed;
    }
}
