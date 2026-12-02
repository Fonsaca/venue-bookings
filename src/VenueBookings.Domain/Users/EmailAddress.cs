using System.Text.RegularExpressions;
using VenueBookings.Domain.Validation;

namespace VenueBookings.Domain.Users;

/// <summary>
/// A user's email address, always trimmed and lowercased so the same mailbox can never be registered twice.
/// </summary>
public sealed partial record EmailAddress
{
    public const int MaxLength = 254;

    private EmailAddress(string value) => Value = value;

    public string Value { get; }

    public static EmailAddress? TryCreate(string? text)
    {
        var normalized = Normalize(text);
        return IsWellFormed(normalized) ? new EmailAddress(normalized) : null;
    }

    public static EmailAddress Parse(string text) =>
        TryCreate(text) ?? throw new ArgumentException($"'{text}' is not a valid email address.", nameof(text));

    public static void Validate(string? text, string field, FieldErrors errors)
    {
        var normalized = Normalize(text);
        if (normalized.Length == 0)
        {
            errors.Add(field, "Email is required.");
        }
        else if (normalized.Length > MaxLength)
        {
            errors.Add(field, $"Email must have at most {MaxLength} characters.");
        }
        else if (!WellFormedAddress().IsMatch(normalized))
        {
            errors.Add(field, "Email is not a valid address.");
        }
    }

    public override string ToString() => Value;

    private static string Normalize(string? text) => (text ?? string.Empty).Trim().ToLowerInvariant();

    private static bool IsWellFormed(string normalized) =>
        normalized.Length <= MaxLength && WellFormedAddress().IsMatch(normalized);

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex WellFormedAddress();
}
