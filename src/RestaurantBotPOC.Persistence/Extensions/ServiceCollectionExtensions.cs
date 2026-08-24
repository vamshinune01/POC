using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Platform.Core.Interfaces;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Persistence.Repositories;

namespace RestaurantBotPOC.Persistence.Extensions;

/// <summary>
/// Service collection extension methods for registering Persistence dependencies.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Configures the DbContext and registers generic/specific repositories and Unit of Work.
    /// </summary>
    public static IServiceCollection AddPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection") 
                               ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

        // Register EF DbContext
        services.AddDbContext<RestaurantBotPOCDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                b => b.MigrationsAssembly(typeof(RestaurantBotPOCDbContext).Assembly.FullName)));

        // Register Unit of Work. UnitOfWork implements both interfaces; both resolve to the same
        // scoped instance so change-tracking/SaveChanges stay unified.
        services.AddScoped<UnitOfWork>();
        services.AddScoped<IPlatformUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork>());
        services.AddScoped<IRestaurantUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork>());

        // Open-generic fallback repository - shared infra, not owned by either module. Most of
        // what it backs (TenantBotCredential, RestaurantTenantSettings, TenantPhoneMapping, ...)
        // is actually constructed directly inside UnitOfWork's lazy-init properties and never
        // resolved through the container at all.
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        services.AddPlatformRepositories();
        services.AddRestaurantRepositories();

        return services;
    }

    /// <summary>
    /// Registers repositories owned by the Platform module.
    /// </summary>
    public static IServiceCollection AddPlatformRepositories(this IServiceCollection services)
    {
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITenantRepository, TenantRepository>();

        return services;
    }

    /// <summary>
    /// Registers repositories owned by the Restaurant industry module.
    /// </summary>
    public static IServiceCollection AddRestaurantRepositories(this IServiceCollection services)
    {
        services.AddScoped<IMenuCategoryRepository, MenuCategoryRepository>();
        services.AddScoped<IMenuItemRepository, MenuItemRepository>();
        services.AddScoped<IAddOnRepository, AddOnRepository>();
        services.AddScoped<ISpiceLevelRepository, SpiceLevelRepository>();
        services.AddScoped<ICustomerRepository, CustomerRepository>();
        services.AddScoped<ICartRepository, CartRepository>();
        services.AddScoped<ICartItemRepository, CartItemRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderItemRepository, OrderItemRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();

        return services;
    }
}
