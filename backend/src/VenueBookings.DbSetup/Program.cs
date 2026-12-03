using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VenueBookings.DbSetup;
using VenueBookings.Infrastructure;
using VenueBookings.Infrastructure.Database;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddPasswordHashing();
builder.Services.AddVenueClock(builder.Configuration);
builder.Services.AddScoped<RoomSeeder>();
builder.Services.AddScoped<DemoUserSeeder>();
builder.Services.AddScoped<DemoBookingSeeder>();

using var host = builder.Build();
var logger = host.Services.GetRequiredService<ILogger<Program>>();

await using var scope = host.Services.CreateAsyncScope();
var database = scope.ServiceProvider.GetRequiredService<VenueBookingsDbContext>().Database;

logger.ApplyingMigrations();
await database.MigrateAsync();
logger.DatabaseIsUpToDate();

var roomsAdded = await scope.ServiceProvider.GetRequiredService<RoomSeeder>().SeedAsync(CancellationToken.None);
logger.RoomsAdded(roomsAdded);

var demoUsersAdded = await scope.ServiceProvider.GetRequiredService<DemoUserSeeder>().SeedAsync(CancellationToken.None);
logger.DemoUsersAdded(demoUsersAdded);

var demoBookingsAdded = await scope.ServiceProvider.GetRequiredService<DemoBookingSeeder>().SeedAsync(CancellationToken.None);
logger.DemoBookingsAdded(demoBookingsAdded);
