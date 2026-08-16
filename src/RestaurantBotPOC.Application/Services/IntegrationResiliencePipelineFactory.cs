using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Platform.Core.Enums;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements <see cref="IIntegrationResiliencePipelineFactory"/> using Polly (Phase 4 Step 6.6):
/// circuit breaker (outermost, fails fast while open) -> bounded retry with exponential backoff ->
/// per-attempt timeout. Pipelines are cached per (tenant, type, provider) key so one tenant's
/// failing provider cannot trip the breaker for another tenant on the same provider.
/// Registered as a singleton (pipelines/circuit-breaker state must outlive a single request to be
/// meaningful), so <see cref="IIntegrationRegistry"/> - a scoped service - is resolved via a fresh
/// <see cref="IServiceScope"/> per status-write rather than injected directly.
/// </summary>
public class IntegrationResiliencePipelineFactory : IIntegrationResiliencePipelineFactory
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<IntegrationResiliencePipelineFactory> _logger;
    private readonly ConcurrentDictionary<string, ResiliencePipeline> _pipelines = new();

    public IntegrationResiliencePipelineFactory(IServiceScopeFactory scopeFactory, ILogger<IntegrationResiliencePipelineFactory> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    private async ValueTask SetIntegrationStatusAsync(Guid tenantId, IntegrationType type, IntegrationStatus status)
    {
        using var scope = _scopeFactory.CreateScope();
        var integrationRegistry = scope.ServiceProvider.GetRequiredService<IIntegrationRegistry>();
        await integrationRegistry.SetStatusAsync(tenantId, type, status);
    }

    public ResiliencePipeline GetPipeline(Guid tenantId, IntegrationType type, string provider)
    {
        var key = $"{tenantId:N}:{type}:{provider}";
        return _pipelines.GetOrAdd(key, _ => BuildPipeline(tenantId, type, provider));
    }

    private ResiliencePipeline BuildPipeline(Guid tenantId, IntegrationType type, string provider)
    {
        return new ResiliencePipelineBuilder()
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions
            {
                FailureRatio = 0.5,
                MinimumThroughput = 10,
                SamplingDuration = TimeSpan.FromSeconds(30),
                BreakDuration = TimeSpan.FromSeconds(30),
                OnOpened = args =>
                {
                    _logger.LogWarning(
                        "Integration circuit opened for tenant {TenantId}, type {IntegrationType}, provider {Provider}. Break duration: {BreakDuration}",
                        tenantId, type, provider, args.BreakDuration);
                    return SetIntegrationStatusAsync(tenantId, type, IntegrationStatus.Error);
                },
                OnClosed = args =>
                {
                    _logger.LogInformation(
                        "Integration circuit closed (recovered) for tenant {TenantId}, type {IntegrationType}, provider {Provider}",
                        tenantId, type, provider);
                    return SetIntegrationStatusAsync(tenantId, type, IntegrationStatus.Active);
                }
            })
            .AddRetry(new RetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                Delay = TimeSpan.FromSeconds(1),
                OnRetry = args =>
                {
                    _logger.LogWarning(
                        "Retrying integration call (attempt {AttemptNumber}) for tenant {TenantId}, type {IntegrationType}, provider {Provider}",
                        args.AttemptNumber + 1, tenantId, type, provider);
                    return ValueTask.CompletedTask;
                }
            })
            .AddTimeout(TimeSpan.FromSeconds(10))
            .Build();
    }
}
