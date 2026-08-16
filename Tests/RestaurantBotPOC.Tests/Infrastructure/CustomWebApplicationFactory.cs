using System.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Tests.Infrastructure;

/// <summary>
/// Boots the real app (real middleware pipeline, real DI wiring, real controllers) against an
/// isolated SQLite in-memory database instead of the real Postgres/Supabase instance, with
/// test-only JWT signing config so tests can mint tokens the app will actually validate.
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string TestJwtSecret = "test-only-jwt-signing-secret-never-used-outside-this-test-run";
    public const string TestJwtIssuer = "RestaurantBotPOC";
    public const string TestJwtAudience = "RestaurantBotPOC-Clients";

    private readonly SqliteConnection _connection = new("Filename=:memory:");

    public CustomWebApplicationFactory()
    {
        // Program.cs reads ConnectionStrings:DefaultConnection and JwtSettings:Secret directly
        // from WebApplicationBuilder.Configuration BEFORE Build() is called, so overrides supplied
        // via ConfigureWebHost's ConfigureAppConfiguration (which only affects the built host) are
        // too late. Environment variables are loaded synchronously by CreateBuilder() itself, so
        // they're visible to Program.cs's early reads - must be set before CreateClient() triggers
        // the entry point.
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", "Host=localhost;Database=unused;Username=unused;Password=unused");
        Environment.SetEnvironmentVariable("JwtSettings__Secret", TestJwtSecret);
        Environment.SetEnvironmentVariable("JwtSettings__Issuer", TestJwtIssuer);
        Environment.SetEnvironmentVariable("JwtSettings__Audience", TestJwtAudience);
        Environment.SetEnvironmentVariable("JwtSettings__ExpiryInMinutes", "120");
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        _connection.Open();

        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<RestaurantBotPOCDbContext>));
            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<RestaurantBotPOCDbContext>(options => options.UseSqlite(_connection));

            using var scope = services.BuildServiceProvider().CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
            db.Database.EnsureCreated();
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
