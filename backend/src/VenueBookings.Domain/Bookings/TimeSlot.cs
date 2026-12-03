using System.Globalization;
using VenueBookings.Domain.Validation;

namespace VenueBookings.Domain.Bookings;

/// <summary>
/// When a booking takes place: one day on the venue's wall clock, from a start time up to, not including, an end time.
/// </summary>
public sealed record TimeSlot
{
    public static TimeSpan MinimumLength { get; } = TimeSpan.FromMinutes(30);

    public TimeSlot(DateOnly date, TimeOnly start, TimeOnly end)
    {
        if (!IsWholeMinute(start) || !IsWholeMinute(end) || LengthBetween(start, end) < MinimumLength)
        {
            throw new ArgumentException($"A slot runs in whole minutes, for at least {MinimumLength.TotalMinutes} minutes, within one day.");
        }

        Date = date;
        Start = start;
        End = end;
    }

    public DateOnly Date { get; }

    public TimeOnly Start { get; }

    public TimeOnly End { get; }

    public DateTime StartsAt => Date.ToDateTime(Start);

    public DateTime EndsAt => Date.ToDateTime(End);

    public bool Overlaps(TimeSlot other) => Date == other.Date && Start < other.End && other.Start < End;

    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Start:h:mm tt}–{End:h:mm tt}");

    public static TimeSlot? Validate(DateOnly? date, TimeOnly? start, TimeOnly? end, FieldErrors errors)
    {
        var valid = true;
        if (date is null)
        {
            errors.Add(nameof(date), "Date is required.");
            valid = false;
        }

        if (start is null)
        {
            errors.Add(nameof(start), "Start time is required.");
            valid = false;
        }
        else if (!IsWholeMinute(start.Value))
        {
            errors.Add(nameof(start), "Start time must be in whole minutes.");
            valid = false;
        }

        if (end is null)
        {
            errors.Add(nameof(end), "End time is required.");
            valid = false;
        }
        else if (!IsWholeMinute(end.Value))
        {
            errors.Add(nameof(end), "End time must be in whole minutes.");
            valid = false;
        }
        else if (start is not null && end <= start)
        {
            errors.Add(nameof(end), "End time must be after the start time, on the same day.");
            valid = false;
        }
        else if (start is not null && LengthBetween(start.Value, end.Value) < MinimumLength)
        {
            errors.Add(nameof(end), $"A booking lasts at least {MinimumLength.TotalMinutes} minutes.");
            valid = false;
        }

        return valid ? new TimeSlot(date!.Value, start!.Value, end!.Value) : null;
    }

    private static bool IsWholeMinute(TimeOnly time) => time.Ticks % TimeSpan.TicksPerMinute == 0;

    private static TimeSpan LengthBetween(TimeOnly start, TimeOnly end) => end.ToTimeSpan() - start.ToTimeSpan();
}
