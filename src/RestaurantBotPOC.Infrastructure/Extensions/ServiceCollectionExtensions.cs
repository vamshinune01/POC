using Microsoft.Extensions.DependencyInjection;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Infrastructure.Security;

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

        return services;
    }
}
