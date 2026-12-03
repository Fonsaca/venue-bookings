using System.Globalization;
using VenueBookings.Domain.Bookings;
using VenueBookings.Domain.Validation;

namespace VenueBookings.Domain.Tests.Bookings;

public sealed class TimeSlotTests
{
    private static readonly DateOnly _day = new(2026, 3, 14);

    [Theory]
    [InlineData("10:00", "10:00", "End time must be after the start time, on the same day.")]
    [InlineData("10:00", "09:00", "End time must be after the start time, on the same day.")]
    [InlineData("22:00", "00:00", "End time must be after the start time, on the same day.")]
    [InlineData("22:00", "01:00", "End time must be after the start time, on the same day.")]
    [InlineData("10:00", "10:29", "A booking lasts at least 30 minutes.")]
    [InlineData("10:00", "10:20", "A booking lasts at least 30 minutes.")]
    public void A_slot_must_end_at_least_30_minutes_after_it_starts_on_the_same_day(string start, string end, string message)
    {
        var errors = new FieldErrors();

        var slot = TimeSlot.Validate(_day, Time(start), Time(end), errors);

        Assert.Null(slot);
        Assert.Equal([message], errors.ToDictionary()["end"]);
    }

    [Theory]
    [InlineData("10:00", "10:30")]
    [InlineData("00:00", "23:59")]
    public void A_slot_of_30_minutes_or_more_within_the_day_is_accepted(string start, string end)
    {
        var errors = new FieldErrors();

        var slot = TimeSlot.Validate(_day, Time(start), Time(end), errors);

        Assert.NotNull(slot);
        Assert.True(errors.IsEmpty);
    }

    [Fact]
    public void Missing_date_and_times_are_each_reported()
    {
        var errors = new FieldErrors();

        TimeSlot.Validate(null, null, null, errors);

        Assert.Equal(["date", "end", "start"], errors.ToDictionary().Keys.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Times_with_seconds_are_refused()
    {
        var errors = new FieldErrors();

        TimeSlot.Validate(_day, new TimeOnly(10, 0, 30), new TimeOnly(11, 0, 15), errors);

        Assert.Equal(["Start time must be in whole minutes."], errors.ToDictionary()["start"]);
        Assert.Equal(["End time must be in whole minutes."], errors.ToDictionary()["end"]);
    }

    [Theory]
    [InlineData(11, 13)]
    [InlineData(9, 16)]
    [InlineData(9, 11)]
    [InlineData(13, 15)]
    [InlineData(10, 14)]
    public void Slots_that_share_any_minute_overlap(int startHour, int endHour)
    {
        var booked = Slot(10, 14);

        Assert.True(booked.Overlaps(Slot(startHour, endHour)));
        Assert.True(Slot(startHour, endHour).Overlaps(booked));
    }

    [Theory]
    [InlineData(14, 16)]
    [InlineData(8, 10)]
    public void Back_to_back_slots_do_not_overlap(int startHour, int endHour) =>
        Assert.False(Slot(10, 14).Overlaps(Slot(startHour, endHour)));

    [Fact]
    public void The_same_hours_on_another_day_do_not_overlap() =>
        Assert.False(Slot(10, 14).Overlaps(new TimeSlot(_day.AddDays(1), new TimeOnly(10, 0), new TimeOnly(14, 0))));

    private static TimeOnly Time(string text) => TimeOnly.Parse(text, CultureInfo.InvariantCulture);

    private static TimeSlot Slot(int startHour, int endHour) => new(_day, new TimeOnly(startHour, 0), new TimeOnly(endHour, 0));
}
