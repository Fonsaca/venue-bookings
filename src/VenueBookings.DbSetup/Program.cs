using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using VenueBookings.DbSetup;
using VenueBookings.Infrastructure.Database;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddDatabase(builder.Configuration);

using var host = builder.Build();
var logger = host.Services.GetRequiredService<ILogger<Program>>();

await using var scope = host.Services.CreateAsyncScope();
var database = scope.ServiceProvider.GetRequiredService<VenueBookingsDbContext>().Database;

logger.ApplyingMigrations();
await database.MigrateAsync();
logger.DatabaseIsUpToDate();
