using VenueBookings.Domain.Bookings;

namespace VenueBookings.Bookings.Api.Bookings;

public sealed record ReservedSlotResponse(Guid RoomId, string RoomName, DateOnly Date, TimeOnly Start, TimeOnly End)
{
    public static ReservedSlotResponse From(ReservedSlot reserved) =>
        new(reserved.Room.Id, reserved.Room.Name, reserved.Slot.Date, reserved.Slot.Start, reserved.Slot.End);
}
