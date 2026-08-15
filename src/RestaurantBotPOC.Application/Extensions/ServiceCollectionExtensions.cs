using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Application.Services;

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

        // Register Application Services
        services.AddScoped<IAuthService, AuthService>();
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
        services.AddScoped<IBotCredentialService, BotCredentialService>();

        return services;
    }
}
