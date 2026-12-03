using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Users;
using TaskManagement.Repository.Entities;

namespace TaskManagement.Repository;

internal sealed class UserRepository(DbContext dbContext) : IUserRepository
{
    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Set<UserEntity>().AnyAsync(user => user.Id == id, cancellationToken);
}
