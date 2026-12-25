using HomeManager.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HomeManager.Api.Services;

/// <summary>
/// Applies pending EF Core migrations at startup, retrying a few times in case
/// the database file is temporarily unavailable.
/// </summary>
public static class DatabaseMigrator
{
    private const int MaxAttempts = 5;

    public static async Task ApplyAsync(IServiceProvider services, ILogger logger)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var scope = services.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<HomeManagerDbContext>();
                await db.Database.MigrateAsync();

                // App Service stores /home on network storage, where SQLite WAL mode
                // is discouraged, and a single-file backup would miss the -wal sidecar.
                // Switch to rollback-journal mode so the database file is self-contained.
                await db.Database.OpenConnectionAsync();
                try
                {
                    await using var command = db.Database.GetDbConnection().CreateCommand();
                    command.CommandText = "PRAGMA journal_mode=DELETE;";
                    var journalMode = await command.ExecuteScalarAsync();
                    logger.LogInformation("SQLite journal mode set to {JournalMode}.", journalMode);
                }
                finally
                {
                    await db.Database.CloseConnectionAsync();
                }

                logger.LogInformation("Database migrations applied.");
                return;
            }
            catch (Exception exception) when (attempt < MaxAttempts)
            {
                var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt));
                logger.LogWarning(
                    exception,
                    "Database migration attempt {Attempt} of {MaxAttempts} failed; retrying in {Delay}.",
                    attempt,
                    MaxAttempts,
                    delay);
                await Task.Delay(delay);
            }
        }
    }
}
