using TaskManagement.Domain.Common;

namespace TaskManagement.Domain.Tasks;

public sealed class TaskItem
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;

    private TaskItem()
    {
        Title = string.Empty;
        Description = string.Empty;
    }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Title { get; private set; }
    public string Description { get; private set; }
    public TaskItemStatus Status { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static TaskItem Create(
        Guid userId,
        string? title,
        string? description,
        TaskItemStatus? status,
        DateOnly? dueDate,
        DateTimeOffset now)
    {
        var details = Validate(title, description, status);

        return new TaskItem
        {
            Id = Guid.CreateVersion7(now),
            UserId = userId,
            Title = details.Title,
            Description = details.Description,
            Status = details.Status,
            DueDate = dueDate,
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    public static TaskItem Restore(
        Guid id,
        Guid userId,
        string title,
        string description,
        TaskItemStatus status,
        DateOnly? dueDate,
        DateTimeOffset createdAt,
        DateTimeOffset updatedAt) => new()
    {
        Id = id,
        UserId = userId,
        Title = title,
        Description = description,
        Status = status,
        DueDate = dueDate,
        CreatedAt = createdAt,
        UpdatedAt = updatedAt,
    };

    public void Update(
        string? title,
        string? description,
        TaskItemStatus? status,
        DateOnly? dueDate,
        DateTimeOffset now)
    {
        var details = Validate(title, description, status);

        Title = details.Title;
        Description = details.Description;
        Status = details.Status;
        DueDate = dueDate;
        UpdatedAt = now;
    }

    public bool BelongsTo(Guid userId) => UserId == userId;

    private static (string Title, string Description, TaskItemStatus Status) Validate(
        string? title,
        string? description,
        TaskItemStatus? status)
    {
        var errors = new Dictionary<string, string[]>();
        var trimmedTitle = title?.Trim() ?? string.Empty;
        var trimmedDescription = description?.Trim() ?? string.Empty;

        if (trimmedTitle.Length == 0)
            errors["title"] = ["Title is required."];
        else if (trimmedTitle.Length > TitleMaxLength)
            errors["title"] = [$"Title must have at most {TitleMaxLength} characters."];

        if (trimmedDescription.Length == 0)
            errors["description"] = ["Description is required."];
        else if (trimmedDescription.Length > DescriptionMaxLength)
            errors["description"] = [$"Description must have at most {DescriptionMaxLength} characters."];

        if (status is null)
            errors["status"] = ["Status is required."];
        else if (!Enum.IsDefined(status.Value))
            errors["status"] = ["Status is invalid."];

        if (errors.Count > 0)
            throw new DomainValidationException(errors);

        return (trimmedTitle, trimmedDescription, status!.Value);
    }
}
