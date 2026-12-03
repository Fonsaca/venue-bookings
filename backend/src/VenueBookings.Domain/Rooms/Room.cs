namespace VenueBookings.Domain.Rooms;

/// <summary>
/// One of the venue's rooms and the most guests it can hold.
/// </summary>
public sealed class Room
{
    public const int NameMaxLength = 50;

    public Room(Guid id, string name, int capacity)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > NameMaxLength)
        {
            throw new ArgumentException($"A room needs a name of 1 to {NameMaxLength} characters.", nameof(name));
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);

        Id = id;
        Name = name;
        Capacity = capacity;
    }

    public Guid Id { get; }

    public string Name { get; }

    public int Capacity { get; }

    public bool Holds(int guests) => guests <= Capacity;
}
