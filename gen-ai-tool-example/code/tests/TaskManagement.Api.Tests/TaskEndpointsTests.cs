using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace TaskManagement.Api.Tests;

public class TaskEndpointsTests : IClassFixture<TaskApiFactory>
{
    private static readonly object ValidBody = new
    {
        title = "Write report",
        description = "Quarterly report",
        status = "Pending",
        due_date = "2026-12-31",
    };

    private readonly HttpClient _client;

    public TaskEndpointsTests(TaskApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static string TasksUrl(Guid userId) => $"/api/users/{userId}/tasks";

    private async Task<JsonElement> CreateTaskAsync(Guid userId)
    {
        var response = await _client.PostAsJsonAsync(TasksUrl(userId), ValidBody, Token);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>(Token);
    }

    [Fact]
    public async Task Post_ValidTask_Returns201WithLocationAndSnakeCaseBody()
    {
        var response = await _client.PostAsJsonAsync(TasksUrl(TaskApiFactory.ExistingUserId), ValidBody, Token);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        var id = body.GetProperty("id").GetGuid();
        Assert.Equal($"{TasksUrl(TaskApiFactory.ExistingUserId)}/{id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal("Pending", body.GetProperty("status").GetString());
        Assert.Equal("2026-12-31", body.GetProperty("due_date").GetString());
    }

    [Fact]
    public async Task Post_MissingRequiredFields_Returns400WithFieldErrors()
    {
        var response = await _client.PostAsJsonAsync(TasksUrl(TaskApiFactory.ExistingUserId), new { }, Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>(Token)).GetProperty("errors");
        Assert.True(errors.TryGetProperty("title", out _));
        Assert.True(errors.TryGetProperty("description", out _));
        Assert.True(errors.TryGetProperty("status", out _));
    }

    [Fact]
    public async Task Post_UnknownStatus_Returns400()
    {
        var body = new { title = "T", description = "D", status = "Archived" };

        var response = await _client.PostAsJsonAsync(TasksUrl(TaskApiFactory.ExistingUserId), body, Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_MalformedJson_Returns400()
    {
        using var content = new StringContent("{ not json", Encoding.UTF8, "application/json");

        var response = await _client.PostAsync(TasksUrl(TaskApiFactory.ExistingUserId), content, Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_UnknownUser_Returns404()
    {
        var response = await _client.PostAsJsonAsync(TasksUrl(Guid.NewGuid()), ValidBody, Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Get_ExistingTask_Returns200()
    {
        var created = await CreateTaskAsync(TaskApiFactory.ExistingUserId);

        var response = await _client.GetAsync(
            $"{TasksUrl(TaskApiFactory.ExistingUserId)}/{created.GetProperty("id").GetGuid()}", Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_TaskOfAnotherUser_Returns404()
    {
        var created = await CreateTaskAsync(TaskApiFactory.OtherUserId);

        var response = await _client.GetAsync(
            $"{TasksUrl(TaskApiFactory.ExistingUserId)}/{created.GetProperty("id").GetGuid()}", Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Get_InvalidTaskId_Returns404()
    {
        var response = await _client.GetAsync($"{TasksUrl(TaskApiFactory.ExistingUserId)}/not-a-guid", Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task List_ExistingUser_Returns200WithOwnTasks()
    {
        await CreateTaskAsync(TaskApiFactory.ExistingUserId);

        var response = await _client.GetAsync(TasksUrl(TaskApiFactory.ExistingUserId), Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tasks = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.NotEqual(0, tasks.GetArrayLength());
        Assert.All(tasks.EnumerateArray(), task =>
            Assert.Equal(TaskApiFactory.ExistingUserId, task.GetProperty("user_id").GetGuid()));
    }

    [Fact]
    public async Task List_UnknownUser_Returns404()
    {
        var response = await _client.GetAsync(TasksUrl(Guid.NewGuid()), Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Put_ValidTask_Returns200WithChanges()
    {
        var created = await CreateTaskAsync(TaskApiFactory.ExistingUserId);
        var url = $"{TasksUrl(TaskApiFactory.ExistingUserId)}/{created.GetProperty("id").GetGuid()}";

        var response = await _client.PutAsJsonAsync(
            url, new { title = "Report sent", description = "Done", status = "Done" }, Token);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Token);
        Assert.Equal("Done", body.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("due_date").ValueKind);
    }

    [Fact]
    public async Task Put_InvalidTask_Returns400()
    {
        var created = await CreateTaskAsync(TaskApiFactory.ExistingUserId);
        var url = $"{TasksUrl(TaskApiFactory.ExistingUserId)}/{created.GetProperty("id").GetGuid()}";

        var response = await _client.PutAsJsonAsync(url, new { title = "", description = "D", status = "Done" }, Token);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Put_UnknownTask_Returns404()
    {
        var response = await _client.PutAsJsonAsync(
            $"{TasksUrl(TaskApiFactory.ExistingUserId)}/{Guid.NewGuid()}", ValidBody, Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Delete_ExistingTask_Returns204ThenGetReturns404()
    {
        var created = await CreateTaskAsync(TaskApiFactory.ExistingUserId);
        var url = $"{TasksUrl(TaskApiFactory.ExistingUserId)}/{created.GetProperty("id").GetGuid()}";

        var deleted = await _client.DeleteAsync(url, Token);
        var afterDelete = await _client.GetAsync(url, Token);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task Delete_UnknownTask_Returns404()
    {
        var response = await _client.DeleteAsync($"{TasksUrl(TaskApiFactory.ExistingUserId)}/{Guid.NewGuid()}", Token);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
