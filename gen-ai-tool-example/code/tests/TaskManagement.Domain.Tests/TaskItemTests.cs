using TaskManagement.Domain.Common;
using TaskManagement.Domain.Tasks;

namespace TaskManagement.Domain.Tests;

public class TaskItemTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    public void Create_WithValidData_SetsAllFields()
    {
        var dueDate = new DateOnly(2026, 12, 31);

        var task = TaskItem.Create(UserId, "  Write report ", " Quarterly ", TaskItemStatus.Pending, dueDate, Now);

        Assert.NotEqual(Guid.Empty, task.Id);
        Assert.Equal(UserId, task.UserId);
        Assert.Equal("Write report", task.Title);
        Assert.Equal("Quarterly", task.Description);
        Assert.Equal(TaskItemStatus.Pending, task.Status);
        Assert.Equal(dueDate, task.DueDate);
        Assert.Equal(Now, task.CreatedAt);
        Assert.Equal(Now, task.UpdatedAt);
    }

    [Fact]
    public void Create_WithoutDueDate_IsAllowed()
    {
        var task = TaskItem.Create(UserId, "Title", "Description", TaskItemStatus.Done, null, Now);

        Assert.Null(task.DueDate);
    }

    [Fact]
    public void Create_WithoutRequiredFields_ReportsEveryFieldAtOnce()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => TaskItem.Create(UserId, " ", null, null, null, Now));

        Assert.Equal(["description", "status", "title"], exception.Errors.Keys.Order());
    }

    [Fact]
    public void Create_WithTitleTooLong_IsRejected()
    {
        var title = new string('a', TaskItem.TitleMaxLength + 1);

        var exception = Assert.Throws<DomainValidationException>(
            () => TaskItem.Create(UserId, title, "Description", TaskItemStatus.Pending, null, Now));

        Assert.Equal(["title"], exception.Errors.Keys);
    }

    [Fact]
    public void Create_WithDescriptionTooLong_IsRejected()
    {
        var description = new string('a', TaskItem.DescriptionMaxLength + 1);

        var exception = Assert.Throws<DomainValidationException>(
            () => TaskItem.Create(UserId, "Title", description, TaskItemStatus.Pending, null, Now));

        Assert.Equal(["description"], exception.Errors.Keys);
    }

    [Fact]
    public void Create_WithUndefinedStatus_IsRejected()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => TaskItem.Create(UserId, "Title", "Description", (TaskItemStatus)99, null, Now));

        Assert.Equal(["status"], exception.Errors.Keys);
    }

    [Fact]
    public void Update_WithValidData_ReplacesFieldsAndKeepsIdentity()
    {
        var task = TaskItem.Create(UserId, "Title", "Description", TaskItemStatus.Pending, null, Now);
        var later = Now.AddHours(1);

        task.Update("New title", "New description", TaskItemStatus.InProgress, new DateOnly(2027, 1, 10), later);

        Assert.Equal("New title", task.Title);
        Assert.Equal("New description", task.Description);
        Assert.Equal(TaskItemStatus.InProgress, task.Status);
        Assert.Equal(new DateOnly(2027, 1, 10), task.DueDate);
        Assert.Equal(Now, task.CreatedAt);
        Assert.Equal(later, task.UpdatedAt);
        Assert.Equal(UserId, task.UserId);
    }

    [Fact]
    public void Update_WithInvalidData_KeepsPreviousState()
    {
        var task = TaskItem.Create(UserId, "Title", "Description", TaskItemStatus.Pending, null, Now);

        Assert.Throws<DomainValidationException>(
            () => task.Update("", "New description", TaskItemStatus.Done, null, Now.AddHours(1)));

        Assert.Equal("Title", task.Title);
        Assert.Equal("Description", task.Description);
        Assert.Equal(TaskItemStatus.Pending, task.Status);
        Assert.Equal(Now, task.UpdatedAt);
    }

    [Fact]
    public void Restore_KeepsStoredState()
    {
        var id = Guid.NewGuid();
        var later = Now.AddDays(1);

        var task = TaskItem.Restore(id, UserId, "Title", "Description", TaskItemStatus.Done, null, Now, later);

        Assert.Equal(id, task.Id);
        Assert.Equal(UserId, task.UserId);
        Assert.Equal(TaskItemStatus.Done, task.Status);
        Assert.Equal(Now, task.CreatedAt);
        Assert.Equal(later, task.UpdatedAt);
    }

    [Fact]
    public void BelongsTo_ComparesOwner()
    {
        var task = TaskItem.Create(UserId, "Title", "Description", TaskItemStatus.Pending, null, Now);

        Assert.True(task.BelongsTo(UserId));
        Assert.False(task.BelongsTo(Guid.NewGuid()));
    }
}
