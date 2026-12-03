using Scalar.AspNetCore;
using VenueBookings.Bookings.Api;
using VenueBookings.Bookings.Api.Bookings;
using VenueBookings.Bookings.Api.Health;
using VenueBookings.Bookings.Api.Rooms;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddBookingsApi(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.MapHealthEndpoints();
app.MapRoomEndpoints();
app.MapBookingEndpoints();

app.Run();
