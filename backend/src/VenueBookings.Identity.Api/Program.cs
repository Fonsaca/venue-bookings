using Scalar.AspNetCore;
using VenueBookings.Identity.Api;
using VenueBookings.Identity.Api.Health;
using VenueBookings.Identity.Api.Sessions;
using VenueBookings.Identity.Api.Users;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddIdentityApi(builder.Configuration);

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
app.MapUserEndpoints();
app.MapSessionEndpoints();

app.Run();
