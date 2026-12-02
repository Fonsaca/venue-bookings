using Microsoft.Extensions.Logging;

namespace VenueBookings.DbSetup;

internal static partial class DbSetupLog
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Applying database migrations…")]
    public static partial void ApplyingMigrations(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Database is up to date.")]
    public static partial void DatabaseIsUpToDate(this ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Demo users added: {Count}.")]
    public static partial void DemoUsersAdded(this ILogger logger, int count);
}
