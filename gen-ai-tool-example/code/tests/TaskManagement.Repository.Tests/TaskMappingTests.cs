using TaskManagement.Domain.Tasks;
using TaskManagement.Repository.Entities;
using TaskManagement.Repository.Mapping;

namespace TaskManagement.Repository.Tests;

public class TaskMappingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ToEntity_ThenToDomain_KeepsEveryField()
    {
        var task = TaskItem.Create(
            Guid.NewGuid(), "Title", "Description", TaskItemStatus.InProgress, new DateOnly(2026, 12, 31), Now);

        var entity = task.ToEntity();
        var restored = entity.ToDomain();

        Assert.Equal("InProgress", entity.Status);
        Assert.Equivalent(task, restored, strict: true);
    }

    [Fact]
    public void CopyFrom_UpdatesMutableFieldsOnly()
    {
        var task = TaskItem.Create(Guid.NewGuid(), "Title", "Description", TaskItemStatus.Pending, null, Now);
        var entity = task.ToEntity();
        task.Update("New", "Changed", TaskItemStatus.Done, new DateOnly(2027, 1, 1), Now.AddHours(1));

        entity.CopyFrom(task);

        Assert.Equal("New", entity.Title);
        Assert.Equal("Changed", entity.Description);
        Assert.Equal("Done", entity.Status);
        Assert.Equal(new DateOnly(2027, 1, 1), entity.DueDate);
        Assert.Equal(Now.AddHours(1), entity.UpdatedAt);
        Assert.Equal(Now, entity.CreatedAt);
    }

    [Fact]
    public void ToDomain_WithUnknownStatus_Throws()
    {
        var entity = new TaskEntity { Id = Guid.NewGuid(), Title = "T", Description = "D", Status = "Archived" };

        Assert.Throws<InvalidOperationException>(() => entity.ToDomain());
    }
}
