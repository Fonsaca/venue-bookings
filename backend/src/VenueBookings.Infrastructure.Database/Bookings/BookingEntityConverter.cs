using VenueBookings.Domain.Bookings;
using VenueBookings.Domain.Users;
using VenueBookings.Infrastructure.Database.Rooms;

namespace VenueBookings.Infrastructure.Database.Bookings;

public static class BookingEntityConverter
{
    public static BookingEntity ToEntity(Booking booking) => new()
    {
        Id = booking.Id,
        CoordinatorId = booking.CoordinatorId,
        RoomId = booking.Room.Id,
        Date = booking.Slot.Date,
        StartTime = booking.Slot.Start,
        EndTime = booking.Slot.End,
        EventName = booking.EventName,
        ClientName = booking.ClientName,
        ClientEmail = booking.ClientEmail?.Value,
        Guests = booking.Guests,
        Notes = booking.Notes,
        Status = ToColumn(booking.Status),
        CreatedAt = booking.CreatedAt,
    };

    public static Booking ToDomain(BookingEntity entity) => Booking.Restore(
        entity.Id,
        entity.CoordinatorId,
        entity.EventName,
        entity.ClientName,
        entity.ClientEmail is null ? null : EmailAddress.Parse(entity.ClientEmail),
        RoomEntityConverter.ToDomain(entity.Room ?? throw new InvalidOperationException("A booking is converted together with its room.")),
        new TimeSlot(entity.Date, entity.StartTime, entity.EndTime),
        entity.Guests,
        entity.Notes,
        Enum.Parse<BookingStatus>(entity.Status),
        entity.CreatedAt);

    public static string ToColumn(BookingStatus status) => status.ToString();
}
