namespace VenueBookings.Domain.Validation;

/// <summary>
/// Every problem found in one input, grouped by the field that caused it, so all of them are reported at once.
/// </summary>
public sealed class FieldErrors
{
    private readonly Dictionary<string, List<string>> _messagesByField = new(StringComparer.Ordinal);

    public bool IsEmpty => _messagesByField.Count == 0;

    public void Add(string field, string message)
    {
        if (!_messagesByField.TryGetValue(field, out var messages))
        {
            messages = [];
            _messagesByField.Add(field, messages);
        }

        messages.Add(message);
    }

    public IReadOnlyDictionary<string, string[]> ToDictionary() =>
        _messagesByField.ToDictionary(entry => entry.Key, entry => entry.Value.ToArray(), StringComparer.Ordinal);
}
