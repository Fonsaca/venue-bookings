using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using VenueBookings.Application.Bookings;
using VenueBookings.Domain;

namespace VenueBookings.Bookings.Api.Bookings;

public static class BookingEndpoints
{
    public const string Route = "/api/bookings";

    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var bookings = endpoints.MapGroup(Route).WithTags("Bookings");

        bookings.MapGet("/", ListAsync)
            .WithName("ListBookings")
            .WithSummary("Lists the coordinator's bookings by the filters, and the rooms other coordinators hold as reserved slots.");

        bookings.MapGet("/{id:guid}", GetAsync)
            .WithName("GetBooking")
            .WithSummary("Returns one of the coordinator's own bookings; someone else's answers 404.");

        bookings.MapPost("/", CreateAsync)
            .WithName("CreateBooking")
            .WithSummary("Records a new booking as a Lead.");

        bookings.MapPut("/{id:guid}", UpdateAsync)
            .WithName("UpdateBooking")
            .WithSummary("Replaces the booking's fields; moving a room-holding booking into a clash answers 409.");

        bookings.MapPut("/{id:guid}/status", ChangeStatusAsync)
            .WithName("ChangeBookingStatus")
            .WithSummary("Moves the booking to another status; a refused transition or a clash answers 409.");

        bookings.MapDelete("/{id:guid}", DeleteAsync)
            .WithName("DeleteBooking")
            .WithSummary("Deletes a Lead; any other status must be cancelled instead (409).");

        return endpoints;
    }

    private static async Task<Results<Ok<BookingListResponse>, ValidationProblem, UnauthorizedHttpResult>> ListAsync(
        [AsParameters] ListBookingsRequest request,
        ClaimsPrincipal principal,
        IBookingService bookings,
        VenueClock clock,
        CancellationToken cancellationToken)
    {
        if (CoordinatorId(principal) is not { } coordinatorId)
        {
            return TypedResults.Unauthorized();
        }

        var listing = await bookings.ListAsync(request, coordinatorId, cancellationToken);
        return listing.IsValid
            ? TypedResults.Ok(BookingListResponse.From(listing.Value, clock.Now()))
            : TypedResults.ValidationProblem(listing.Errors.ToDictionary());
    }

    private static async Task<Results<Ok<BookingResponse>, NotFound, UnauthorizedHttpResult>> GetAsync(
        Guid id,
        ClaimsPrincipal principal,
        IBookingService bookings,
        VenueClock clock,
        CancellationToken cancellationToken)
    {
        if (CoordinatorId(principal) is not { } coordinatorId)
        {
            return TypedResults.Unauthorized();
        }

        var booking = await bookings.FindAsync(id, coordinatorId, cancellationToken);
        return booking is null ? TypedResults.NotFound() : TypedResults.Ok(BookingResponse.From(booking, clock.Now()));
    }

    private static async Task<Results<Created<BookingResponse>, ValidationProblem, UnauthorizedHttpResult>> CreateAsync(
        SaveBookingRequest request,
        ClaimsPrincipal principal,
        IBookingService bookings,
        VenueClock clock,
        CancellationToken cancellationToken)
    {
        if (CoordinatorId(principal) is not { } coordinatorId)
        {
            return TypedResults.Unauthorized();
        }

        var result = await bookings.CreateAsync(request, coordinatorId, cancellationToken);
        return result.Succeeded
            ? TypedResults.Created($"{Route}/{result.Booking.Id}", BookingResponse.From(result.Booking, clock.Now()))
            : TypedResults.ValidationProblem(result.Errors.ToDictionary());
    }

    private static async Task<Results<Ok<BookingResponse>, ValidationProblem, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> UpdateAsync(
        Guid id,
        SaveBookingRequest request,
        ClaimsPrincipal principal,
        IBookingService bookings,
        VenueClock clock,
        CancellationToken cancellationToken)
    {
        if (CoordinatorId(principal) is not { } coordinatorId)
        {
            return TypedResults.Unauthorized();
        }

        var result = await bookings.UpdateAsync(id, request, coordinatorId, cancellationToken);
        return result switch
        {
            { Succeeded: true } => TypedResults.Ok(BookingResponse.From(result.Booking, clock.Now())),
            { NotFound: true } => TypedResults.NotFound(),
            { Conflict: { } conflict } => Conflict(conflict.Message),
            _ => TypedResults.ValidationProblem(result.Errors.ToDictionary()),
        };
    }

    private static async Task<Results<Ok<BookingResponse>, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> ChangeStatusAsync(
        Guid id,
        ChangeBookingStatusRequest request,
        ClaimsPrincipal principal,
        IBookingService bookings,
        VenueClock clock,
        CancellationToken cancellationToken)
    {
        if (CoordinatorId(principal) is not { } coordinatorId)
        {
            return TypedResults.Unauthorized();
        }

        var result = await bookings.ChangeStatusAsync(id, request, coordinatorId, cancellationToken);
        return result switch
        {
            { Succeeded: true } => TypedResults.Ok(BookingResponse.From(result.Booking, clock.Now())),
            { NotFound: true } => TypedResults.NotFound(),
            _ => Conflict(result.Conflict!.Message),
        };
    }

    private static async Task<Results<NoContent, NotFound, ProblemHttpResult, UnauthorizedHttpResult>> DeleteAsync(
        Guid id,
        ClaimsPrincipal principal,
        IBookingService bookings,
        CancellationToken cancellationToken)
    {
        if (CoordinatorId(principal) is not { } coordinatorId)
        {
            return TypedResults.Unauthorized();
        }

        var result = await bookings.DeleteAsync(id, coordinatorId, cancellationToken);
        return result switch
        {
            { Succeeded: true } => TypedResults.NoContent(),
            { NotFound: true } => TypedResults.NotFound(),
            _ => Conflict(result.Conflict!.Message),
        };
    }

    private static Guid? CoordinatorId(ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id) ? id : null;

    private static ProblemHttpResult Conflict(string message) =>
        TypedResults.Problem(detail: message, statusCode: StatusCodes.Status409Conflict);
}
