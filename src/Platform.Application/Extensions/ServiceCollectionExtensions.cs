using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.Configuration;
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
    public static IServiceCollection AddPlatformModuleServices(this IServiceCollection services, IConfiguration configuration)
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

        // Real provider (Gemini) whenever a key is configured; RuleBasedAIOrchestrator (a
        // deterministic tool-dispatch protocol, not real NLU) otherwise - same "Mock until
        // configured" shape as payments/notifications. This is also what the existing test suite
        // exercises, since it has no live API access and needs deterministic behavior.
        var geminiApiKey = configuration["GeminiSettings:ApiKey"];
        if (!string.IsNullOrWhiteSpace(geminiApiKey))
        {
            services.AddHttpClient<IAIOrchestrator, GeminiAIOrchestrator>(client =>
            {
                client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
                client.Timeout = TimeSpan.FromSeconds(30);
            });
        }
        else
        {
            services.AddScoped<IAIOrchestrator, RuleBasedAIOrchestrator>();
        }

        services.AddScoped<IAuditService, AuditService>();
        services.AddScoped<IIntegrationRegistry, IntegrationRegistry>();
        services.AddSingleton<IIntegrationResiliencePipelineFactory, IntegrationResiliencePipelineFactory>();
        services.AddScoped<IWebhookIdempotencyStore, WebhookIdempotencyStore>();
        services.AddScoped<IPlatformPaymentService, PlatformPaymentService>();
        services.AddScoped<IPlatformNotificationService, PlatformNotificationService>();
        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();

        // Default providers - every tenant gets "Mock" until they configure a real one via
        // IIntegrationRegistry. "Stripe"/"Twilio" are also selectable today - same fake-charge/
        // fake-send behavior as "Mock", just shaped like the real provider's data (pi_... /
        // SM... references) - so a tenant can be configured to look Stripe/Twilio-backed with zero
        // real credentials or billing. A real adapter later registers under the SAME provider name
        // ("Stripe", "Twilio"); nothing else in Platform changes.
        services.AddScoped<IPaymentAdapter, MockPaymentAdapter>();
        services.AddScoped<IPaymentAdapter, MockStripePaymentAdapter>();
        services.AddScoped<INotificationAdapter, MockNotificationAdapter>();
        services.AddScoped<INotificationAdapter, MockTwilioNotificationAdapter>();

        return services;
    }
}
