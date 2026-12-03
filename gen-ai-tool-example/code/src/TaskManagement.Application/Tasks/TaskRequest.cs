using TaskManagement.Domain.Tasks;

namespace TaskManagement.Application.Tasks;

public sealed record TaskRequest(string? Title, string? Description, TaskItemStatus? Status, DateOnly? DueDate);
