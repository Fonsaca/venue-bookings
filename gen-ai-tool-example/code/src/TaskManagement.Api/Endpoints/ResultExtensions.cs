using TaskManagement.Application.Common;

namespace TaskManagement.Api.Endpoints;

internal static class ResultExtensions
{
    public static IResult ToHttpResult<T>(this Result<T> result, Func<T, IResult> onSuccess) => result.Status switch
    {
        ResultStatus.Success => onSuccess(result.Value!),
        ResultStatus.NotFound => TypedResults.Problem(statusCode: StatusCodes.Status404NotFound, detail: result.Error),
        ResultStatus.Invalid => TypedResults.ValidationProblem(
            result.Errors.ToDictionary(error => error.Key, error => error.Value)),
        _ => throw new InvalidOperationException($"Unsupported result status '{result.Status}'."),
    };
}
