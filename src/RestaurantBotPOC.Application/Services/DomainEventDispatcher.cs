using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Contracts.Platform;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements <see cref="IDomainEventDispatcher"/> by resolving every registered
/// IDomainEventHandler&lt;TEvent&gt; for the published event's concrete type and invoking them
/// independently - one handler throwing does not prevent the others from running, the same
/// per-operation isolation already used by DataCleanupBackgroundService.
/// </summary>
public class DomainEventDispatcher : IDomainEventDispatcher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<DomainEventDispatcher> _logger;

    public DomainEventDispatcher(IServiceProvider serviceProvider, ILogger<DomainEventDispatcher> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var handlers = _serviceProvider.GetServices<IDomainEventHandler<TEvent>>();

        foreach (var handler in handlers)
        {
            try
            {
                await handler.HandleAsync(domainEvent, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Domain event handler {Handler} failed for event {Event}.", handler.GetType().Name, typeof(TEvent).Name);
            }
        }
    }
}
