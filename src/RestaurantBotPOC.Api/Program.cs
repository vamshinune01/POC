using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Platform.Application.Extensions;
using Modules.Restaurant.Application.Extensions;
using Platform.Infrastructure.Extensions;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Persistence.Extensions;
using RestaurantBotPOC.Persistence.Seed;
using Modules.Restaurant.Api.BackgroundServices;
using RestaurantBotPOC.Api.Middleware;

try
{
    var builder = WebApplication.CreateBuilder(args);

    // 1. Configure Serilog Logging
    Log.Logger = new LoggerConfiguration()
        .ReadFrom.Configuration(builder.Configuration)
        .Enrich.FromLogContext()
        .CreateLogger();

    builder.Host.UseSerilog();

    Log.Information("Starting RestaurantBotPOC API...");

    // 2. Add Clean Architecture Layers
    builder.Services.AddMemoryCache();
    builder.Services.AddPlatformModuleServices(builder.Configuration);
    builder.Services.AddRestaurantModuleServices();
    builder.Services.AddInfrastructureServices();
    builder.Services.AddPersistenceServices(builder.Configuration);

    // Controllers live in Platform.Api and Modules.Restaurant.Api, not this Host assembly -
    // AddControllers() only scans the entry assembly by default, so each module's controller
    // assembly must be added explicitly or its routes silently disappear (no compile error).
    builder.Services.AddControllers()
        .AddApplicationPart(typeof(Platform.Api.Controllers.AuthController).Assembly)
        .AddApplicationPart(typeof(Modules.Restaurant.Api.Controllers.CartController).Assembly);
    builder.Services.AddEndpointsApiExplorer();

    builder.Services.AddHealthChecks()
        .AddDbContextCheck<RestaurantBotPOCDbContext>(name: "database", tags: new[] { "ready" });

    builder.Services.AddHostedService<DataCleanupBackgroundService>();

    // 3. Configure CORS (Allow localhost Angular app)
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("AngularApp", policy =>
        {
            policy.WithOrigins("http://localhost:4200", "https://localhost:4200", "http://localhost:5173", "https://localhost:5173")
                  .AllowAnyHeader()
                  .AllowAnyMethod()
                  .AllowCredentials();
        });
    });

    // 4. Configure JWT Authentication
    var jwtSecret = builder.Configuration["JwtSettings:Secret"] 
                    ?? throw new InvalidOperationException("JWT Secret key is missing from configuration.");
    var jwtKey = Encoding.UTF8.GetBytes(jwtSecret);

    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(jwtKey),
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["JwtSettings:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["JwtSettings:Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

    // 5. Configure Swagger with JWT Support
    builder.Services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "RestaurantBotPOC API",
            Version = "v1",
            Description = "AI Tenant Ordering System Proof of Concept Backend API"
        });

        // Eager load XML documentation file if available
        var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
        var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
        if (File.Exists(xmlPath))
        {
            options.IncludeXmlComments(xmlPath);
        }

        // Add Bearer authentication configuration
        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Name = "Authorization",
            Type = SecuritySchemeType.ApiKey,
            Scheme = "Bearer",
            BearerFormat = "JWT",
            In = ParameterLocation.Header,
            Description = "JWT Authorization header using the Bearer scheme. \r\n\r\n Enter 'Bearer' [space] and then your token in the text input below.\r\n\r\nExample: \"Bearer 12345abcdef\""
        });

        options.AddSecurityRequirement(new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer"
                    }
                },
                Array.Empty<string>()
            }
        });
    });

    var app = builder.Build();

    // 6. Database Migrations & Seeding at Startup - skipped in the "Testing" environment, where
    // WebApplicationFactory-based integration tests build their own isolated schema directly
    // (real Postgres migrations contain provider-specific SQL that doesn't run against a test DB).
    if (!app.Environment.IsEnvironment("Testing"))
    {
        Log.Information("Initializing database migrations and seeding...");
        await DatabaseSeeder.SeedAsync(app.Services);
    }

    // 7. Request pipeline configuration
    app.UseMiddleware<ExceptionMiddleware>();
    app.UseMiddleware<BotCredentialResolutionMiddleware>();

    app.UseRouting();

    // Enable Swagger in all environments for POC discovery
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "RestaurantBotPOC API v1");
        c.RoutePrefix = "swagger";
    });

    app.UseSerilogRequestLogging();

    app.UseHttpsRedirection();

    app.UseCors("AngularApp");

    // TenantResolutionMiddleware must run after UseAuthentication() - it reads JWT claims from
    // context.User, which authentication populates. It must also run before UseAuthorization()/
    // MapControllers() so AuthorizeTenantAttribute sees an already-resolved, claims-verified
    // tenant context rather than deriving from scratch on every request.
    app.UseAuthentication();
    app.UseMiddleware<TenantResolutionMiddleware>();
    app.UseAuthorization();

    app.MapControllers();

    app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
    app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly.");
}
finally
{
    Log.CloseAndFlush();
}

/// <summary>
/// Testability marker - top-level statements otherwise generate an internal Program class that
/// WebApplicationFactory&lt;Program&gt; (used by integration tests) cannot see. No behavior change.
/// </summary>
public partial class Program { }
