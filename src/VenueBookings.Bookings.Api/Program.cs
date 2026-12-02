using Scalar.AspNetCore;
using VenueBookings.Bookings.Api;
using VenueBookings.Bookings.Api.Health;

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

app.Run();
