using VenueBookings.Domain.Validation;

namespace VenueBookings.Domain.Users;

/// <summary>
/// The email and password typed at login; it tells whether they belong to a user without revealing which one was wrong.
/// </summary>
public sealed class Credentials
{
    private Credentials(string email, string password)
    {
        Email = EmailAddress.TryCreate(email);
        Password = password;
    }

    public EmailAddress? Email { get; }

    private string Password { get; }

    public static Validated<Credentials> Create(string? email, string? password)
    {
        var errors = new FieldErrors();
        if (string.IsNullOrWhiteSpace(email))
        {
            errors.Add(nameof(email), "Email is required.");
        }

        if (string.IsNullOrEmpty(password))
        {
            errors.Add(nameof(password), "Password is required.");
        }

        return errors.IsEmpty
            ? new Validated<Credentials>(new Credentials(email!, password!))
            : new Validated<Credentials>(errors);
    }

    public User? Authenticate(User? userWithThisEmail, IPasswordHasher passwordHasher)
    {
        var passwordMatches = passwordHasher.Verify(userWithThisEmail?.PasswordHash, Password);
        return userWithThisEmail is not null && passwordMatches ? userWithThisEmail : null;
    }
}
