namespace TaskManagement.Application.Common;

public enum ResultStatus
{
    Success,
    NotFound,
    Invalid,
}

public sealed class Result<T>
{
    internal Result(ResultStatus status, T? value, string? error, IReadOnlyDictionary<string, string[]>? errors)
    {
        Status = status;
        Value = value;
        Error = error;
        Errors = errors ?? new Dictionary<string, string[]>();
    }

    public ResultStatus Status { get; }
    public T? Value { get; }
    public string? Error { get; }
    public IReadOnlyDictionary<string, string[]> Errors { get; }
}

public static class Result
{
    public static Result<T> Success<T>(T value) => new(ResultStatus.Success, value, null, null);
    public static Result<T> NotFound<T>(string error) => new(ResultStatus.NotFound, default, error, null);
    public static Result<T> Invalid<T>(IReadOnlyDictionary<string, string[]> errors) =>
        new(ResultStatus.Invalid, default, null, errors);
}

public readonly record struct Unit
{
    public static Unit Value => default;
}
