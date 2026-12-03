using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TaskManagement.Application.Tasks;
using TaskManagement.Application.Users;
using TaskManagement.TestDoubles;

namespace TaskManagement.Api.Tests;

public sealed class TaskApiFactory : WebApplicationFactory<Program>
{
    public static readonly Guid ExistingUserId = Guid.NewGuid();
    public static readonly Guid OtherUserId = Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:TaskManagement", "Host=unused;Database=unused");
        builder.UseSetting("Database:ApplyMigrationsOnStartup", "false");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<ITaskRepository>();
            services.RemoveAll<IUserRepository>();
            services.AddSingleton<ITaskRepository, InMemoryTaskRepository>();
            services.AddSingleton<IUserRepository>(new InMemoryUserRepository(ExistingUserId, OtherUserId));
        });
    }
}
