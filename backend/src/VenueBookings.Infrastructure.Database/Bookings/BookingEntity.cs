using VenueBookings.Infrastructure.Database.Rooms;

namespace VenueBookings.Infrastructure.Database.Bookings;

public sealed class BookingEntity
{
    public Guid Id { get; set; }

    public Guid CoordinatorId { get; set; }

    public Guid RoomId { get; set; }

    public RoomEntity? Room { get; set; }

    public DateOnly Date { get; set; }

    public TimeOnly StartTime { get; set; }

    public TimeOnly EndTime { get; set; }

    public string EventName { get; set; } = string.Empty;

    public string ClientName { get; set; } = string.Empty;

    public string? ClientEmail { get; set; }

    public int Guests { get; set; }

    public string? Notes { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}
