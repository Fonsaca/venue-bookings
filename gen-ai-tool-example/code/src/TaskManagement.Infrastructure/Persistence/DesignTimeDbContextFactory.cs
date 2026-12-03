using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TaskManagement.Infrastructure.Persistence;

internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<TaskManagementDbContext>
{
    public TaskManagementDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TaskManagementDbContext>();
        DependencyInjection.Configure(options, "Host=localhost;Database=task_management_design");
        return new TaskManagementDbContext(options.Options);
    }
}
