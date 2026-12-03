using System.Text.Json.Serialization;
using VenueBookings.Application.Bookings;
using VenueBookings.Application.Rooms;
using VenueBookings.Infrastructure;
using VenueBookings.Infrastructure.Database;

namespace VenueBookings.Bookings.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddBookingsApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructure(configuration);
        services.AddDatabase(configuration);
        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<IBookingService, BookingService>();
        services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
        services.PostConfigure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
        services.AddProblemDetails();
        services.AddOpenApi();
        return services;
    }
}
