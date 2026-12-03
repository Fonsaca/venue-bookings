using System.Diagnostics.CodeAnalysis;

namespace VenueBookings.Domain.Validation;

/// <summary>
/// The outcome of building a domain object from user input: the object when the input is valid, its field errors otherwise.
/// </summary>
public sealed class Validated<T>
    where T : class
{
    public Validated(T value)
    {
        Value = value;
        Errors = new FieldErrors();
    }

    public Validated(FieldErrors errors)
    {
        if (errors.IsEmpty)
        {
            throw new ArgumentException("An invalid outcome needs at least one field error.", nameof(errors));
        }

        Errors = errors;
    }

    public T? Value { get; }

    public FieldErrors Errors { get; }

    [MemberNotNullWhen(true, nameof(Value))]
    public bool IsValid => Value is not null;
}
