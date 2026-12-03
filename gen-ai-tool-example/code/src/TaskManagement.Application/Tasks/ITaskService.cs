using TaskManagement.Application.Common;

namespace TaskManagement.Application.Tasks;

public interface ITaskService
{
    Task<Result<IReadOnlyList<TaskResponse>>> ListAsync(Guid userId, CancellationToken cancellationToken);
    Task<Result<TaskResponse>> GetAsync(Guid userId, Guid taskId, CancellationToken cancellationToken);
    Task<Result<TaskResponse>> CreateAsync(Guid userId, TaskRequest request, CancellationToken cancellationToken);
    Task<Result<TaskResponse>> UpdateAsync(Guid userId, Guid taskId, TaskRequest request, CancellationToken cancellationToken);
    Task<Result<Unit>> DeleteAsync(Guid userId, Guid taskId, CancellationToken cancellationToken);
}
