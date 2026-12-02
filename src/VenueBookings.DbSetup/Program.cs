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
builder.Services.AddScoped<DemoUserSeeder>();

using var host = builder.Build();
var logger = host.Services.GetRequiredService<ILogger<Program>>();

await using var scope = host.Services.CreateAsyncScope();
var database = scope.ServiceProvider.GetRequiredService<VenueBookingsDbContext>().Database;

logger.ApplyingMigrations();
await database.MigrateAsync();
logger.DatabaseIsUpToDate();

var demoUsersAdded = await scope.ServiceProvider.GetRequiredService<DemoUserSeeder>().SeedAsync(CancellationToken.None);
logger.DemoUsersAdded(demoUsersAdded);
