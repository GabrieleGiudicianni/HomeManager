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
