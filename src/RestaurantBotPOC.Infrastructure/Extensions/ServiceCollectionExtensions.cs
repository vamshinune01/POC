using Microsoft.Extensions.DependencyInjection;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Platform.Core.Interfaces;
using RestaurantBotPOC.Infrastructure.Security;
using RestaurantBotPOC.Infrastructure.Services;

namespace RestaurantBotPOC.Infrastructure.Extensions;

/// <summary>
/// Service collection extension methods for registering Infrastructure dependencies.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers infrastructure services like cryptography and token generation.
    /// </summary>
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.AddSingleton<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<ITenantContext, TenantContext>();
        services.AddScoped<ITenantBoundary, TenantBoundary>();

        return services;
    }
}
