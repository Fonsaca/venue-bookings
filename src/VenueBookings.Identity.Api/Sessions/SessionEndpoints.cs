using Microsoft.AspNetCore.Http.HttpResults;
using VenueBookings.Application.Users;

namespace VenueBookings.Identity.Api.Sessions;

public static class SessionEndpoints
{
    public const string InvalidCredentialsMessage = "Invalid email or password.";

    public static IEndpointRouteBuilder MapSessionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/sessions", LogInAsync)
            .WithName("LogIn")
            .WithTags("Sessions")
            .WithSummary("Logs a coordinator in and returns a token valid for 60 minutes.")
            .AllowAnonymous();

        return endpoints;
    }

    private static async Task<Results<Ok<SessionResponse>, ValidationProblem, ProblemHttpResult>> LogInAsync(
        LogInRequest request,
        IUserAccountService accounts,
        CancellationToken cancellationToken)
    {
        var result = await accounts.LogInAsync(request, cancellationToken);
        if (result.Succeeded)
        {
            return TypedResults.Ok(SessionResponse.From(result.Session));
        }

        if (result.CredentialsRejected)
        {
            return TypedResults.Problem(detail: InvalidCredentialsMessage, statusCode: StatusCodes.Status401Unauthorized);
        }

        return TypedResults.ValidationProblem(result.Errors.ToDictionary());
    }
}
