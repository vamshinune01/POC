using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RestaurantBotPOC.Domain.Interfaces;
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

        // Register Repositories and Unit of Work. UnitOfWork implements both interfaces; both
        // resolve to the same scoped instance so change-tracking/SaveChanges stay unified.
        services.AddScoped<UnitOfWork>();
        services.AddScoped<IPlatformUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork>());
        services.AddScoped<IRestaurantUnitOfWork>(sp => sp.GetRequiredService<UnitOfWork>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITenantRepository, TenantRepository>();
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
        services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));

        return services;
    }
}
