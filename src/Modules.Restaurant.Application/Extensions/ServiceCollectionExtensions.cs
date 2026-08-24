using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Modules.Restaurant.Application.Events;
using Modules.Restaurant.Application.Events.Handlers;
using Modules.Restaurant.Application.Interfaces;
using Modules.Restaurant.Application.Services;
using Modules.Restaurant.Application.Services.AITools;
using Platform.Application.Interfaces;
using RestaurantBotPOC.Contracts.Platform;

namespace Modules.Restaurant.Application.Extensions;

/// <summary>
/// Registers services owned by the Restaurant industry module. Self-contained - registers its own
/// AutoMapper profiles and validators, and its own AI tools, so this module can be added/removed
/// without touching Platform registration.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddRestaurantModuleServices(this IServiceCollection services)
    {
        services.AddAutoMapper(Assembly.GetExecutingAssembly());
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        // ITenantService is a Platform interface, but its implementation lives here: it composes
        // the platform Tenant entity with RestaurantTenantSettings into one API response (a
        // pre-existing Phase 2 design choice) - Platform.Application can't see restaurant entities,
        // so this is the correct side of the boundary for it to live on.
        services.AddScoped<ITenantService, TenantService>();

        services.AddScoped<IMenuCategoryService, MenuCategoryService>();
        services.AddScoped<IMenuItemService, MenuItemService>();
        services.AddScoped<IAddOnService, AddOnService>();
        services.AddScoped<ISpiceLevelService, SpiceLevelService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IBotOrderingService, BotOrderingService>();
        services.AddScoped<IOtpService, OtpService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<ICustomerIssueService, CustomerIssueService>();
        services.AddScoped<IExternalOrderSyncService, ExternalOrderSyncService>();
        services.AddScoped<IDataCleanupService, DataCleanupService>();

        // Restaurant module's AI-callable tools, resolved by ToolRegistry via IEnumerable<IAITool>.
        services.AddScoped<IAITool, SearchMenuTool>();
        services.AddScoped<IAITool, AddToCartTool>();
        services.AddScoped<IAITool, CreateOrderTool>();

        services.AddScoped<IDomainEventHandler<OrderCreatedEvent>, NotificationOrderCreatedHandler>();
        services.AddScoped<IDomainEventHandler<OrderCreatedEvent>, MeteringOrderCreatedHandler>();
        services.AddScoped<IDomainEventHandler<OrderCreatedEvent>, AuditOrderCreatedHandler>();

        return services;
    }
}
