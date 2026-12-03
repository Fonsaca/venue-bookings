using VenueBookings.Domain.Bookings;
using VenueBookings.TestSupport.Bookings;

namespace VenueBookings.Domain.Tests.Bookings;

public sealed class BookingDeletionTests
{
    [Fact]
    public void A_lead_can_be_deleted()
    {
        var lead = new BookingBuilder().Build();

        Assert.True(lead.CanBeDeleted);
        Assert.Null(lead.Delete());
    }

    [Theory]
    [InlineData(BookingStatus.Tentative)]
    [InlineData(BookingStatus.Confirmed)]
    public void An_open_booking_past_lead_is_cancelled_instead_of_deleted(BookingStatus status)
    {
        var booking = new BookingBuilder().WithStatus(status).Build();

        Assert.False(booking.CanBeDeleted);
        Assert.Equal($"Only Lead bookings can be deleted; cancel this {status} booking instead.", booking.Delete()?.Message);
    }

    [Theory]
    [InlineData(BookingStatus.Completed)]
    [InlineData(BookingStatus.Cancelled)]
    public void A_final_booking_stays_on_record(BookingStatus status)
    {
        var booking = new BookingBuilder().WithStatus(status).Build();

        Assert.False(booking.CanBeDeleted);
        Assert.Equal($"Only Lead bookings can be deleted; a {status} booking stays on record.", booking.Delete()?.Message);
    }
}
