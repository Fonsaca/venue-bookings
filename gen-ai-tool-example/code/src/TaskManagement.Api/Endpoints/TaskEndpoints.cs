using TaskManagement.Application.Tasks;

namespace TaskManagement.Api.Endpoints;

internal static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/users/{userId:guid}/tasks").WithTags("Tasks");

        group.MapGet("/", async (Guid userId, ITaskService service, CancellationToken cancellationToken) =>
                (await service.ListAsync(userId, cancellationToken)).ToHttpResult(TypedResults.Ok))
            .WithName("ListTasks")
            .Produces<IReadOnlyList<TaskResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{taskId:guid}", async (Guid userId, Guid taskId, ITaskService service, CancellationToken cancellationToken) =>
                (await service.GetAsync(userId, taskId, cancellationToken)).ToHttpResult(TypedResults.Ok))
            .WithName("GetTask")
            .Produces<TaskResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/", async (Guid userId, TaskRequest request, ITaskService service, CancellationToken cancellationToken) =>
                (await service.CreateAsync(userId, request, cancellationToken)).ToHttpResult(task =>
                    TypedResults.CreatedAtRoute(task, "GetTask", new { userId, taskId = task.Id })))
            .WithName("CreateTask")
            .Produces<TaskResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{taskId:guid}", async (Guid userId, Guid taskId, TaskRequest request, ITaskService service, CancellationToken cancellationToken) =>
                (await service.UpdateAsync(userId, taskId, request, cancellationToken)).ToHttpResult(TypedResults.Ok))
            .WithName("UpdateTask")
            .Produces<TaskResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{taskId:guid}", async (Guid userId, Guid taskId, ITaskService service, CancellationToken cancellationToken) =>
                (await service.DeleteAsync(userId, taskId, cancellationToken)).ToHttpResult(_ => TypedResults.NoContent()))
            .WithName("DeleteTask")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }
}
