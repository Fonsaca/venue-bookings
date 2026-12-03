using VenueBookings.Domain.Bookings;
using VenueBookings.TestSupport.Bookings;
using VenueBookings.TestSupport.Rooms;

namespace VenueBookings.Domain.Tests.Bookings;

public sealed class BookingFormTests
{
    [Fact]
    public void A_complete_form_is_accepted_with_texts_trimmed_and_the_email_normalized()
    {
        var form = new BookingFormBuilder()
            .WithEventName("  Harper wedding ")
            .WithClientName(" Olivia Harper ")
            .WithClientEmail(" Olivia@Example.COM ")
            .WithNotes("  Vegan menu  ")
            .ForNewBooking();

        Assert.True(form.IsValid);
        Assert.Equal("Harper wedding", form.Value.EventName);
        Assert.Equal("Olivia Harper", form.Value.ClientName);
        Assert.Equal("olivia@example.com", form.Value.ClientEmail?.Value);
        Assert.Equal("Vegan menu", form.Value.Notes);
    }

    [Fact]
    public void Every_missing_required_field_is_reported_at_once()
    {
        var form = new BookingFormBuilder()
            .WithEventName(" ")
            .WithClientName(null)
            .InRoom(null, null)
            .On(null)
            .From(null, null)
            .WithGuests(null)
            .ForNewBooking();

        Assert.False(form.IsValid);
        var errors = form.Errors.ToDictionary();
        Assert.Equal(["clientName", "date", "end", "eventName", "guests", "roomId", "start"], errors.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(["Event name is required."], errors["eventName"]);
        Assert.Equal(["Room is required."], errors["roomId"]);
        Assert.Equal(["Guests is required."], errors["guests"]);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void Event_and_client_names_have_1_to_100_characters(int length, bool accepted)
    {
        var text = new string('a', length);

        var form = new BookingFormBuilder().WithEventName(text).WithClientName(text).ForNewBooking();

        Assert.Equal(accepted, form.IsValid);
        if (!accepted)
        {
            Assert.Equal(["Event name must have at most 100 characters."], form.Errors.ToDictionary()["eventName"]);
            Assert.Equal(["Client name must have at most 100 characters."], form.Errors.ToDictionary()["clientName"]);
        }
    }

    [Theory]
    [InlineData(1000, true)]
    [InlineData(1001, false)]
    public void Notes_have_at_most_1000_characters(int length, bool accepted) =>
        Assert.Equal(accepted, new BookingFormBuilder().WithNotes(new string('n', length)).ForNewBooking().IsValid);

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("olivia@example.com", true)]
    [InlineData("olivia@example", false)]
    [InlineData("olivia example.com", false)]
    public void Client_email_is_optional_but_must_be_valid_when_given(string? email, bool accepted)
    {
        var form = new BookingFormBuilder().WithClientEmail(email).ForNewBooking();

        Assert.Equal(accepted, form.IsValid);
        if (accepted)
        {
            Assert.Equal(string.IsNullOrEmpty(email) ? null : email, form.Value?.ClientEmail?.Value);
        }
        else
        {
            Assert.True(form.Errors.ToDictionary().ContainsKey("clientEmail"));
        }
    }

    [Theory]
    [InlineData(0, "Guests must be at least 1.")]
    [InlineData(-1, "Guests must be at least 1.")]
    public void Guests_are_at_least_one(int guests, string message) =>
        Assert.Equal([message], new BookingFormBuilder().WithGuests(guests).ForNewBooking().Errors.ToDictionary()["guests"]);

    [Fact]
    public void A_room_not_on_the_venue_list_is_refused()
    {
        var form = new BookingFormBuilder().InRoom(Guid.NewGuid(), null).ForNewBooking();

        Assert.Equal(["Room is not one of the venue's rooms."], form.Errors.ToDictionary()["roomId"]);
    }

    public static TheoryData<string, int, bool> CapacityBoundaries => new()
    {
        { "Boardroom", 20, true },
        { "Boardroom", 21, false },
        { "Garden Terrace", 80, true },
        { "Garden Terrace", 81, false },
        { "Main Hall", 200, true },
        { "Main Hall", 201, false },
    };

    [Theory]
    [MemberData(nameof(CapacityBoundaries))]
    public void Guests_must_fit_the_room(string roomName, int guests, bool accepted)
    {
        var room = TestRooms.All.Single(candidate => candidate.Name == roomName);

        var form = new BookingFormBuilder().InRoom(room).WithGuests(guests).ForNewBooking();

        Assert.Equal(accepted, form.IsValid);
        if (!accepted)
        {
            Assert.Equal([$"{room.Name} holds up to {room.Capacity} guests."], form.Errors.ToDictionary()["guests"]);
        }
    }

    [Fact]
    public void A_start_earlier_today_is_in_the_past()
    {
        var form = new BookingFormBuilder().On(new DateOnly(2026, 3, 14)).From(9, 11).At(new DateTime(2026, 3, 14, 10, 0, 0)).ForNewBooking();

        Assert.Equal(["Start time can't be in the past."], form.Errors.ToDictionary()["start"]);
    }

    [Fact]
    public void A_date_before_today_is_in_the_past()
    {
        var form = new BookingFormBuilder().On(new DateOnly(2026, 3, 13)).At(new DateTime(2026, 3, 14, 8, 0, 0)).ForNewBooking();

        Assert.Equal(["Date can't be in the past."], form.Errors.ToDictionary()["date"]);
    }

    [Theory]
    [InlineData(10, 0, true)]
    [InlineData(10, 1, false)]
    [InlineData(9, 59, true)]
    public void A_booking_may_start_now_or_later_today(int hour, int minute, bool accepted)
    {
        var now = new DateTime(2026, 3, 14, hour, minute, 0);

        var form = new BookingFormBuilder().On(new DateOnly(2026, 3, 14)).From(10, 12).At(now).ForNewBooking();

        Assert.Equal(accepted, form.IsValid);
    }

    [Fact]
    public void Editing_a_started_booking_without_moving_it_skips_the_past_check()
    {
        var booking = new BookingBuilder().On(new DateOnly(2026, 3, 14)).From(10, 14).Build();
        var duringTheEvent = new DateTime(2026, 3, 14, 11, 0, 0);

        var form = new BookingFormBuilder().On(new DateOnly(2026, 3, 14)).From(10, 14).WithNotes("Extra chairs").At(duringTheEvent)
            .ForChangeOf(booking);

        Assert.True(form.IsValid);
    }

    [Fact]
    public void Moving_a_booking_into_the_past_is_refused()
    {
        var booking = new BookingBuilder().On(new DateOnly(2026, 3, 14)).From(14, 16).Build();
        var now = new DateTime(2026, 3, 14, 11, 0, 0);

        var form = new BookingFormBuilder().On(new DateOnly(2026, 3, 14)).From(9, 11).At(now).ForChangeOf(booking);

        Assert.Equal(["Start time can't be in the past."], form.Errors.ToDictionary()["start"]);
    }
}
