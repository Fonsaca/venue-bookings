using TaskManagement.Application.Users;

namespace TaskManagement.TestDoubles;

public sealed class InMemoryUserRepository(params Guid[] existingUserIds) : IUserRepository
{
    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(existingUserIds.Contains(id));
}
