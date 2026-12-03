using VenueBookings.Application.Users;
using VenueBookings.Domain.Users;

namespace VenueBookings.TestSupport.Users;

public sealed class FakeUserRepository : IUserRepository
{
    private readonly List<User> _users = [];

    public IReadOnlyList<User> Users => _users;

    public FakeUserRepository With(params User[] users)
    {
        _users.AddRange(users);
        return this;
    }

    public Task<bool> ExistsWithEmailAsync(EmailAddress email, CancellationToken cancellationToken) =>
        Task.FromResult(_users.Exists(user => user.Email == email));

    public Task<User?> FindByEmailAsync(EmailAddress email, CancellationToken cancellationToken) =>
        Task.FromResult(_users.Find(user => user.Email == email));

    public Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_users.Find(user => user.Id == id));

    public Task AddAsync(User user, CancellationToken cancellationToken)
    {
        _users.Add(user);
        return Task.CompletedTask;
    }
}
