using Scalar.AspNetCore;
using VenueBookings.Identity.Api;
using VenueBookings.Identity.Api.Health;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddIdentityApi(builder.Configuration);

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.MapHealthEndpoints();

app.Run();
