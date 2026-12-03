using Microsoft.Extensions.Time.Testing;
using TaskManagement.Application.Common;
using TaskManagement.Application.Tasks;
using TaskManagement.TestDoubles;
using TaskManagement.Domain.Tasks;

namespace TaskManagement.Application.Tests;

public class TaskServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();
    private static readonly TaskRequest ValidRequest =
        new("Write report", "Quarterly report", TaskItemStatus.Pending, new DateOnly(2026, 12, 31));

    private readonly InMemoryTaskRepository _tasks = new();
    private readonly FakeTimeProvider _time = new(Now);
    private readonly TaskService _service;

    public TaskServiceTests()
    {
        _service = new TaskService(_tasks, new InMemoryUserRepository(UserId, OtherUserId), _time);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Create_ForExistingUser_PersistsTask()
    {
        var result = await _service.CreateAsync(UserId, ValidRequest, Token);

        Assert.Equal(ResultStatus.Success, result.Status);
        var stored = Assert.Single(_tasks.Items);
        Assert.Equal(stored.Id, result.Value!.Id);
        Assert.Equal(UserId, result.Value.UserId);
        Assert.Equal(Now, result.Value.CreatedAt);
    }

    [Fact]
    public async Task Create_ForUnknownUser_ReturnsNotFound()
    {
        var result = await _service.CreateAsync(Guid.NewGuid(), ValidRequest, Token);

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Empty(_tasks.Items);
    }

    [Fact]
    public async Task Create_WithMissingFields_ReturnsInvalidWithoutPersisting()
    {
        var result = await _service.CreateAsync(UserId, new TaskRequest(null, null, null, null), Token);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal(["description", "status", "title"], result.Errors.Keys.Order());
        Assert.Empty(_tasks.Items);
    }

    [Fact]
    public async Task Get_OwnTask_ReturnsIt()
    {
        var created = await _service.CreateAsync(UserId, ValidRequest, Token);

        var result = await _service.GetAsync(UserId, created.Value!.Id, Token);

        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.Equal("Write report", result.Value!.Title);
    }

    [Fact]
    public async Task Get_TaskOfAnotherUser_ReturnsNotFound()
    {
        var created = await _service.CreateAsync(OtherUserId, ValidRequest, Token);

        var result = await _service.GetAsync(UserId, created.Value!.Id, Token);

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Get_UnknownTask_ReturnsNotFound()
    {
        var result = await _service.GetAsync(UserId, Guid.NewGuid(), Token);

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task List_ReturnsOnlyTasksOfTheUser()
    {
        await _service.CreateAsync(UserId, ValidRequest, Token);
        await _service.CreateAsync(UserId, ValidRequest with { Title = "Second" }, Token);
        await _service.CreateAsync(OtherUserId, ValidRequest, Token);

        var result = await _service.ListAsync(UserId, Token);

        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.Equal(2, result.Value!.Count);
        Assert.All(result.Value, task => Assert.Equal(UserId, task.UserId));
    }

    [Fact]
    public async Task List_ForUnknownUser_ReturnsNotFound()
    {
        var result = await _service.ListAsync(Guid.NewGuid(), Token);

        Assert.Equal(ResultStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Update_OwnTask_ChangesFieldsAndTimestamp()
    {
        var created = await _service.CreateAsync(UserId, ValidRequest, Token);
        _time.Advance(TimeSpan.FromHours(2));

        var result = await _service.UpdateAsync(
            UserId, created.Value!.Id, new TaskRequest("Done report", "Sent", TaskItemStatus.Done, null), Token);

        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.Equal(TaskItemStatus.Done, result.Value!.Status);
        Assert.Null(result.Value.DueDate);
        Assert.Equal(Now.AddHours(2), result.Value.UpdatedAt);
        Assert.Equal(1, _tasks.UpdateCalls);
    }

    [Fact]
    public async Task Update_WithInvalidData_ReturnsInvalidWithoutSaving()
    {
        var created = await _service.CreateAsync(UserId, ValidRequest, Token);

        var result = await _service.UpdateAsync(
            UserId, created.Value!.Id, ValidRequest with { Title = "" }, Token);

        Assert.Equal(ResultStatus.Invalid, result.Status);
        Assert.Equal(0, _tasks.UpdateCalls);
    }

    [Fact]
    public async Task Update_TaskOfAnotherUser_ReturnsNotFound()
    {
        var created = await _service.CreateAsync(OtherUserId, ValidRequest, Token);

        var result = await _service.UpdateAsync(UserId, created.Value!.Id, ValidRequest, Token);

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Equal(0, _tasks.UpdateCalls);
    }

    [Fact]
    public async Task Delete_OwnTask_RemovesIt()
    {
        var created = await _service.CreateAsync(UserId, ValidRequest, Token);

        var result = await _service.DeleteAsync(UserId, created.Value!.Id, Token);

        Assert.Equal(ResultStatus.Success, result.Status);
        Assert.Empty(_tasks.Items);
    }

    [Fact]
    public async Task Delete_TaskOfAnotherUser_ReturnsNotFoundAndKeepsIt()
    {
        var created = await _service.CreateAsync(OtherUserId, ValidRequest, Token);

        var result = await _service.DeleteAsync(UserId, created.Value!.Id, Token);

        Assert.Equal(ResultStatus.NotFound, result.Status);
        Assert.Single(_tasks.Items);
    }
}
