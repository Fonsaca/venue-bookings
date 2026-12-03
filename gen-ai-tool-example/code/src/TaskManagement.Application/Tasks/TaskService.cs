using TaskManagement.Application.Common;
using TaskManagement.Domain.Common;
using TaskManagement.Domain.Tasks;
using TaskManagement.Application.Users;

namespace TaskManagement.Application.Tasks;

public sealed class TaskService(
    ITaskRepository tasks,
    IUserRepository users,
    TimeProvider timeProvider) : ITaskService
{
    private const string UserNotFound = "User not found.";
    private const string TaskNotFound = "Task not found.";

    public async Task<Result<IReadOnlyList<TaskResponse>>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (!await users.ExistsAsync(userId, cancellationToken))
            return Result.NotFound<IReadOnlyList<TaskResponse>>(UserNotFound);

        var userTasks = await tasks.ListByUserAsync(userId, cancellationToken);
        return Result.Success<IReadOnlyList<TaskResponse>>(userTasks.Select(TaskResponse.From).ToList());
    }

    public async Task<Result<TaskResponse>> GetAsync(Guid userId, Guid taskId, CancellationToken cancellationToken)
    {
        var task = await FindOwnedTaskAsync(userId, taskId, cancellationToken);
        return task is null
            ? Result.NotFound<TaskResponse>(TaskNotFound)
            : Result.Success<TaskResponse>(TaskResponse.From(task));
    }

    public async Task<Result<TaskResponse>> CreateAsync(Guid userId, TaskRequest request, CancellationToken cancellationToken)
    {
        if (!await users.ExistsAsync(userId, cancellationToken))
            return Result.NotFound<TaskResponse>(UserNotFound);

        TaskItem task;
        try
        {
            task = TaskItem.Create(
                userId, request.Title, request.Description, request.Status, request.DueDate, timeProvider.GetUtcNow());
        }
        catch (DomainValidationException exception)
        {
            return Result.Invalid<TaskResponse>(exception.Errors);
        }

        await tasks.AddAsync(task, cancellationToken);
        return Result.Success<TaskResponse>(TaskResponse.From(task));
    }

    public async Task<Result<TaskResponse>> UpdateAsync(
        Guid userId, Guid taskId, TaskRequest request, CancellationToken cancellationToken)
    {
        var task = await FindOwnedTaskAsync(userId, taskId, cancellationToken);
        if (task is null)
            return Result.NotFound<TaskResponse>(TaskNotFound);

        try
        {
            task.Update(request.Title, request.Description, request.Status, request.DueDate, timeProvider.GetUtcNow());
        }
        catch (DomainValidationException exception)
        {
            return Result.Invalid<TaskResponse>(exception.Errors);
        }

        await tasks.UpdateAsync(task, cancellationToken);
        return Result.Success<TaskResponse>(TaskResponse.From(task));
    }

    public async Task<Result<Unit>> DeleteAsync(Guid userId, Guid taskId, CancellationToken cancellationToken)
    {
        var task = await FindOwnedTaskAsync(userId, taskId, cancellationToken);
        if (task is null)
            return Result.NotFound<Unit>(TaskNotFound);

        await tasks.DeleteAsync(task, cancellationToken);
        return Result.Success<Unit>(Unit.Value);
    }

    private async Task<TaskItem?> FindOwnedTaskAsync(Guid userId, Guid taskId, CancellationToken cancellationToken)
    {
        var task = await tasks.GetByIdAsync(taskId, cancellationToken);
        return task is not null && task.BelongsTo(userId) ? task : null;
    }
}
