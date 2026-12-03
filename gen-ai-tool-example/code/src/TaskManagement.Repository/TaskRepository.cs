using Microsoft.EntityFrameworkCore;
using TaskManagement.Application.Tasks;
using TaskManagement.Domain.Tasks;
using TaskManagement.Repository.Entities;
using TaskManagement.Repository.Mapping;

namespace TaskManagement.Repository;

internal sealed class TaskRepository(DbContext dbContext) : ITaskRepository
{
    private DbSet<TaskEntity> Tasks => dbContext.Set<TaskEntity>();

    public async Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var entity = await Tasks.AsNoTracking().SingleOrDefaultAsync(task => task.Id == id, cancellationToken);
        return entity?.ToDomain();
    }

    public async Task<IReadOnlyList<TaskItem>> ListByUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var entities = await Tasks
            .AsNoTracking()
            .Where(task => task.UserId == userId)
            .OrderBy(task => task.CreatedAt)
            .ToListAsync(cancellationToken);
        return entities.Select(entity => entity.ToDomain()).ToList();
    }

    public async Task AddAsync(TaskItem task, CancellationToken cancellationToken)
    {
        Tasks.Add(task.ToEntity());
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(TaskItem task, CancellationToken cancellationToken)
    {
        var entity = await Tasks.SingleOrDefaultAsync(stored => stored.Id == task.Id, cancellationToken)
            ?? throw new InvalidOperationException($"Task '{task.Id}' no longer exists.");
        entity.CopyFrom(task);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task DeleteAsync(TaskItem task, CancellationToken cancellationToken) =>
        Tasks.Where(stored => stored.Id == task.Id).ExecuteDeleteAsync(cancellationToken);
}
