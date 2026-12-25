using HomeManager.Api.Services;
using HomeManager.Infrastructure;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace HomeManager.Api.Tests;

public sealed class DatabaseTests : IDisposable
{
    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        $"homemanager-db-{Guid.NewGuid():N}");

    public DatabaseTests()
    {
        Directory.CreateDirectory(_directory);
    }

    [Fact]
    public async Task Startup_switches_sqlite_journal_mode_to_delete()
    {
        var path = Path.Combine(_directory, "journal.db");

        await using (var connection = new SqliteConnection($"Data Source={path}"))
        {
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA journal_mode=WAL;";
            await command.ExecuteScalarAsync();
        }

        var services = new ServiceCollection();
        services.AddDbContext<HomeManagerDbContext>(options => options.UseSqlite($"Data Source={path}"));

        await using var provider = services.BuildServiceProvider();
        await DatabaseMigrator.ApplyAsync(provider, NullLogger.Instance);

        await using var verify = new SqliteConnection($"Data Source={path}");
        await verify.OpenAsync();
        await using var verifyCommand = verify.CreateCommand();
        verifyCommand.CommandText = "PRAGMA journal_mode;";
        var mode = (string?)await verifyCommand.ExecuteScalarAsync();

        Assert.Equal("delete", mode, ignoreCase: true);
        Assert.False(File.Exists(path + "-wal"));
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();

        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }

        GC.SuppressFinalize(this);
    }
}
