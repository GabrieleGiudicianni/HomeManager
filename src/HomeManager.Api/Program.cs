using HomeManager.Api.Services;
using HomeManager.Infrastructure;
using HomeManager.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });
builder.Services.AddOpenApi();

var isLocalEnvironment = builder.Environment.IsDevelopment()
    || builder.Environment.IsEnvironment("Testing");

// The connection string is never committed: local development reads it from
// appsettings.Development.json, while production reads ConnectionStrings__Default.
var connectionString = builder.Configuration.GetConnectionString("Default");

if (!string.IsNullOrWhiteSpace(connectionString))
{
    // SQLite keeps the database in a single file. Resolve relative paths from
    // the content root and create the parent folder (for example /home/data on
    // Azure App Service) before opening the database.
    var sqlite = new SqliteConnectionStringBuilder(connectionString);

    if (!string.IsNullOrWhiteSpace(sqlite.DataSource)
        && !string.Equals(sqlite.DataSource, ":memory:", StringComparison.OrdinalIgnoreCase))
    {
        var databasePath = Path.IsPathRooted(sqlite.DataSource)
            ? sqlite.DataSource
            : Path.Combine(builder.Environment.ContentRootPath, sqlite.DataSource);
        var databaseDirectory = Path.GetDirectoryName(databasePath);

        if (!string.IsNullOrEmpty(databaseDirectory))
        {
            Directory.CreateDirectory(databaseDirectory);
        }

        sqlite.DataSource = databasePath;
    }

    var resolvedConnectionString = sqlite.ConnectionString;
    builder.Services.AddDbContext<HomeManagerDbContext>(options =>
        options.UseSqlite(resolvedConnectionString));
}
else if (!builder.Environment.IsEnvironment("Testing"))
{
    throw new InvalidOperationException(
        "Connection string 'Default' not found. Set the ConnectionStrings__Default environment variable.");
}

// Keep data protection keys on the persistent App Service home directory so
// users stay signed in across restarts and deployments.
var dataProtection = builder.Services
    .AddDataProtection()
    .SetApplicationName("HomeManager");

var dataProtectionKeysPath = builder.Configuration["DataProtection:KeysPath"];
if (string.IsNullOrWhiteSpace(dataProtectionKeysPath)
    && !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID")))
{
    var home = Environment.GetEnvironmentVariable("HOME");
    if (!string.IsNullOrWhiteSpace(home))
    {
        dataProtectionKeysPath = Path.Combine(home, "DataProtection-Keys");
    }
}

if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
}

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<HomeManagerDbContext>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "HomeManager.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    // Production cookies are HTTPS-only; local development and tests may run on HTTP.
    options.Cookie.SecurePolicy = isLocalEnvironment
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
    options.ExpireTimeSpan = TimeSpan.FromDays(14);
    options.SlidingExpiration = true;

    // Return proper status codes instead of redirecting to a login page.
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    };
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (!isLocalEnvironment)
{
    // Azure App Service terminates TLS in front of the app and forwards the
    // original scheme. The app is only reachable through the platform proxy.
    var forwardedHeaders = new ForwardedHeadersOptions
    {
        ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto,
    };
    forwardedHeaders.KnownIPNetworks.Clear();
    forwardedHeaders.KnownProxies.Clear();

    app.UseForwardedHeaders(forwardedHeaders);
    app.UseHsts();
}

app.UseHttpsRedirection();

// In production the compiled Vue app is published to wwwroot and served by the
// API, so frontend and backend share the same origin.
var spaIndexPath = string.IsNullOrWhiteSpace(app.Environment.WebRootPath)
    ? null
    : Path.Combine(app.Environment.WebRootPath, "index.html");
var servesSpa = spaIndexPath is not null && File.Exists(spaIndexPath);

if (servesSpa)
{
    app.UseDefaultFiles();
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = context =>
        {
            var fileName = context.File.Name;
            if (fileName.Equals("sw.js", StringComparison.OrdinalIgnoreCase)
                || fileName.Equals("manifest.webmanifest", StringComparison.OrdinalIgnoreCase)
                || fileName.Equals("index.html", StringComparison.OrdinalIgnoreCase))
            {
                // The service worker, manifest and shell must be revalidated so
                // deployments and app updates are picked up promptly.
                context.Context.Response.Headers.CacheControl = "no-cache";
            }
        },
    });
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

if (servesSpa)
{
    // Unknown API routes must stay API 404s instead of falling back to the SPA.
    app.MapFallback("/api/{**path}", () => Results.NotFound());
    app.MapFallbackToFile("index.html");
}

if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    await DatabaseMigrator.ApplyAsync(app.Services, app.Logger);
}

app.Run();

/// <summary>
/// Entry point marker used by integration tests through WebApplicationFactory.
/// </summary>
public partial class Program;
