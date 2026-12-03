using VenueBookings.Domain.Validation;

namespace VenueBookings.Domain.Users;

/// <summary>
/// A coordinator who logs in to manage bookings, identified by a unique email; the password is only ever kept hashed.
/// </summary>
public sealed class User
{
    public const int NameMaxLength = 100;
    public const int PasswordMinLength = 8;
    public const int PasswordMaxLength = 128;

    private User(Guid id, string name, EmailAddress email, string passwordHash)
    {
        Id = id;
        Name = name;
        Email = email;
        PasswordHash = passwordHash;
    }

    public Guid Id { get; }

    public string Name { get; }

    public EmailAddress Email { get; }

    public string PasswordHash { get; }

    public static User Restore(Guid id, string name, EmailAddress email, string passwordHash) =>
        new(id, name, email, passwordHash);

    public static Validated<User> Register(
        string? name,
        string? email,
        string? password,
        bool emailAlreadyRegistered,
        IPasswordHasher passwordHasher)
    {
        var errors = new FieldErrors();
        var trimmedName = (name ?? string.Empty).Trim();

        if (trimmedName.Length == 0)
        {
            errors.Add(nameof(name), "Name is required.");
        }
        else if (trimmedName.Length > NameMaxLength)
        {
            errors.Add(nameof(name), $"Name must have at most {NameMaxLength} characters.");
        }

        EmailAddress.Validate(email, nameof(email), errors);
        if (emailAlreadyRegistered)
        {
            errors.Add(nameof(email), "Email already registered.");
        }

        if (string.IsNullOrEmpty(password))
        {
            errors.Add(nameof(password), "Password is required.");
        }
        else if (password.Length < PasswordMinLength)
        {
            errors.Add(nameof(password), $"Password must have at least {PasswordMinLength} characters.");
        }
        else if (password.Length > PasswordMaxLength)
        {
            errors.Add(nameof(password), $"Password must have at most {PasswordMaxLength} characters.");
        }

        if (!errors.IsEmpty)
        {
            return new Validated<User>(errors);
        }

        return new Validated<User>(new User(
            Guid.CreateVersion7(),
            trimmedName,
            EmailAddress.Parse(email!),
            passwordHasher.Hash(password!)));
    }
}
