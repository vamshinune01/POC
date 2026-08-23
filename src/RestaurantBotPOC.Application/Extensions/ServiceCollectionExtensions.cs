using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using RestaurantBotPOC.Application.Events;
using RestaurantBotPOC.Application.Events.Handlers;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Application.Services;
using RestaurantBotPOC.Application.Services.AI;
using RestaurantBotPOC.Application.Services.AITools;
using RestaurantBotPOC.Contracts.Platform;

namespace RestaurantBotPOC.Application.Extensions;

/// <summary>
/// Service collection extension methods for registering Application dependencies.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all application layer services, validators, and mapping profiles.
    /// </summary>
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        // Register AutoMapper
        services.AddAutoMapper(Assembly.GetExecutingAssembly());

        // Register FluentValidation
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        services.AddPlatformModuleServices();
        services.AddRestaurantModuleServices();

        return services;
    }

    /// <summary>
    /// Registers services owned by the Platform module (cross-industry: auth, tenant management,
    /// bot credentials).
    /// </summary>
    public static IServiceCollection AddPlatformModuleServices(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITenantService, TenantService>();
        services.AddScoped<IBotCredentialService, BotCredentialService>();
        services.AddScoped<IUsageMeter, UsageMeter>();
        services.AddScoped<IBillingService, BillingService>();
        services.AddScoped<IWorkflowEngine, WorkflowEngine>();
        services.AddScoped<IToolRegistry, ToolRegistry>();
        services.AddSingleton<IConversationContextStore, InMemoryConversationContextStore>();
        services.AddScoped<IAIOrchestrator, RuleBasedAIOrchestrator>();
        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IIntegrationRegistry, IntegrationRegistry>();
        services.AddSingleton<IIntegrationResiliencePipelineFactory, IntegrationResiliencePipelineFactory>();
        services.AddScoped<IPlatformPaymentService, PlatformPaymentService>();
        services.AddScoped<IPlatformNotificationService, PlatformNotificationService>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        return services;
    }

    /// <summary>
    /// Registers services owned by the Restaurant industry module.
    /// </summary>
    public static IServiceCollection AddRestaurantModuleServices(this IServiceCollection services)
    {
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
