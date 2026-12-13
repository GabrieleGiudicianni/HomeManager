using HomeManager.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace HomeManager.Api.Tests;

/// <summary>
/// Runs the API in memory, backed by a private SQLite database so every
/// test starts from an empty schema.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public ApiFactory()
    {
        _connection.Open();

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<HomeManagerDbContext>();
        db.Database.EnsureCreated();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<HomeManagerDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<HomeManagerDbContext>>();
            services.RemoveAll<HomeManagerDbContext>();

            services.AddDbContext<HomeManagerDbContext>(options => options.UseSqlite(_connection));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }
}
