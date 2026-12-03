using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.IdentityModel.JsonWebTokens;
using VenueBookings.Application.Users;
using VenueBookings.Identity.Api.Sessions;

namespace VenueBookings.Identity.Api.Users;

public static class UserEndpoints
{
    public const string CurrentUserRoute = "/api/users/me";

    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var users = endpoints.MapGroup("/api/users").WithTags("Users");

        users.MapPost("/", RegisterAsync)
            .WithName("RegisterUser")
            .WithSummary("Creates a coordinator account and logs it in.")
            .AllowAnonymous();

        users.MapGet("/me", GetCurrentUserAsync)
            .WithName("GetCurrentUser")
            .WithSummary("Returns the logged-in coordinator; an empty body when the account no longer exists.");

        return endpoints;
    }

    private static async Task<Results<Created<SessionResponse>, ValidationProblem>> RegisterAsync(
        RegisterUserRequest request,
        IUserAccountService accounts,
        CancellationToken cancellationToken)
    {
        var result = await accounts.RegisterAsync(request, cancellationToken);
        if (!result.Succeeded)
        {
            return TypedResults.ValidationProblem(result.Errors.ToDictionary());
        }

        return TypedResults.Created(CurrentUserRoute, SessionResponse.From(result.Session));
    }

    private static async Task<Results<Ok<UserResponse>, Ok, UnauthorizedHttpResult>> GetCurrentUserAsync(
        ClaimsPrincipal principal,
        IUserAccountService accounts,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out var userId))
        {
            return TypedResults.Unauthorized();
        }

        var user = await accounts.FindByIdAsync(userId, cancellationToken);
        return user is null ? TypedResults.Ok() : TypedResults.Ok(UserResponse.From(user));
    }
}
