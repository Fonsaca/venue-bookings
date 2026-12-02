using System.Diagnostics.CodeAnalysis;
using VenueBookings.Domain.Validation;

namespace VenueBookings.Application.Users;

public sealed class SessionResult
{
    private SessionResult(UserSession? session, FieldErrors? errors, bool credentialsRejected)
    {
        Session = session;
        Errors = errors ?? new FieldErrors();
        CredentialsRejected = credentialsRejected;
    }

    public UserSession? Session { get; }

    public FieldErrors Errors { get; }

    public bool CredentialsRejected { get; }

    [MemberNotNullWhen(true, nameof(Session))]
    public bool Succeeded => Session is not null;

    public static SessionResult Started(UserSession session) => new(session, null, false);

    public static SessionResult Invalid(FieldErrors errors) => new(null, errors, false);

    public static SessionResult Rejected() => new(null, null, true);
}
