using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Platform.Application.Interfaces;
using Platform.Application.Services;
using Platform.Application.Services.AI;
using Platform.Application.Services.Integrations;
using RestaurantBotPOC.Contracts.Platform;

namespace Platform.Application.Extensions;

/// <summary>
/// Registers services owned by the Platform module (cross-industry: auth, tenant management,
/// bot credentials, billing, metering, workflow engine, audit, integration registry, AI
/// orchestration). Self-contained - registers its own AutoMapper profiles and validators rather
/// than relying on a combined entry point, so the Host can wire Platform up without knowing
/// anything about which industry modules are also registered.
/// </summary>
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPlatformModuleServices(this IServiceCollection services)
    {
        services.AddAutoMapper(Assembly.GetExecutingAssembly());
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        services.AddScoped<IAuthService, AuthService>();
        // ITenantService's concrete implementation lives in Modules.Restaurant.Application
        // (registered there) - it composes Tenant with RestaurantTenantSettings into one response,
        // a pre-existing Phase 2 design choice, not something a Platform-only project can see.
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
        services.AddScoped<IWebhookIdempotencyStore, WebhookIdempotencyStore>();
        services.AddScoped<IPlatformPaymentService, PlatformPaymentService>();
        services.AddScoped<IPlatformNotificationService, PlatformNotificationService>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        // Default providers - every tenant gets these until they configure a real one via
        // IIntegrationRegistry. A real adapter (StripePaymentAdapter, TwilioNotificationAdapter,
        // ...) registers alongside these the same way; nothing else in Platform changes.
        services.AddScoped<IPaymentAdapter, MockPaymentAdapter>();
        services.AddScoped<INotificationAdapter, MockNotificationAdapter>();

        return services;
    }
}
