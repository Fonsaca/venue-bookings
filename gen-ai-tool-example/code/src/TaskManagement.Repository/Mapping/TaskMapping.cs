using TaskManagement.Domain.Tasks;
using TaskManagement.Repository.Entities;

namespace TaskManagement.Repository.Mapping;

internal static class TaskMapping
{
    public static TaskItem ToDomain(this TaskEntity entity) => TaskItem.Restore(
        entity.Id,
        entity.UserId,
        entity.Title,
        entity.Description,
        ParseStatus(entity),
        entity.DueDate,
        entity.CreatedAt,
        entity.UpdatedAt);

    public static TaskEntity ToEntity(this TaskItem task)
    {
        var entity = new TaskEntity { Id = task.Id, UserId = task.UserId, CreatedAt = task.CreatedAt };
        entity.CopyFrom(task);
        return entity;
    }

    public static void CopyFrom(this TaskEntity entity, TaskItem task)
    {
        entity.Title = task.Title;
        entity.Description = task.Description;
        entity.Status = task.Status.ToString();
        entity.DueDate = task.DueDate;
        entity.UpdatedAt = task.UpdatedAt;
    }

    private static TaskItemStatus ParseStatus(TaskEntity entity) =>
        Enum.TryParse<TaskItemStatus>(entity.Status, out var status) && Enum.IsDefined(status)
            ? status
            : throw new InvalidOperationException($"Task '{entity.Id}' has unknown status '{entity.Status}'.");
}
