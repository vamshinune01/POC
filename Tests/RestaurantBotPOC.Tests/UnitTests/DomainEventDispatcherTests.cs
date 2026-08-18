using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RestaurantBotPOC.Application.Services;
using RestaurantBotPOC.Contracts.Platform;
using Xunit;

namespace RestaurantBotPOC.Tests.UnitTests;

public record TestEvent(string Value);

/// <summary>
/// Pure unit tests for DomainEventDispatcher - no DB, no HTTP, just DI + mocked handlers.
/// </summary>
public class DomainEventDispatcherTests
{
    private static DomainEventDispatcher CreateDispatcher(IServiceCollection services)
    {
        services.AddSingleton(NullLogger<DomainEventDispatcher>.Instance as
            Microsoft.Extensions.Logging.ILogger<DomainEventDispatcher>);
        var provider = services.BuildServiceProvider();
        return new DomainEventDispatcher(provider, provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<DomainEventDispatcher>>());
    }

    [Fact]
    public async Task PublishAsync_InvokesEveryRegisteredHandlerForTheEventType()
    {
        var handler1 = new Mock<IDomainEventHandler<TestEvent>>();
        var handler2 = new Mock<IDomainEventHandler<TestEvent>>();
        var services = new ServiceCollection();
        services.AddSingleton(handler1.Object);
        services.AddSingleton(handler2.Object);
        var dispatcher = CreateDispatcher(services);

        var domainEvent = new TestEvent("hello");
        await dispatcher.PublishAsync(domainEvent);

        handler1.Verify(h => h.HandleAsync(domainEvent, It.IsAny<CancellationToken>()), Times.Once);
        handler2.Verify(h => h.HandleAsync(domainEvent, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublishAsync_OneHandlerThrows_OtherHandlersStillRun()
    {
        var throwingHandler = new Mock<IDomainEventHandler<TestEvent>>();
        throwingHandler
            .Setup(h => h.HandleAsync(It.IsAny<TestEvent>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("handler failure"));
        var succeedingHandler = new Mock<IDomainEventHandler<TestEvent>>();

        var services = new ServiceCollection();
        services.AddSingleton(throwingHandler.Object);
        services.AddSingleton(succeedingHandler.Object);
        var dispatcher = CreateDispatcher(services);

        var domainEvent = new TestEvent("hello");
        await dispatcher.PublishAsync(domainEvent); // must not throw

        succeedingHandler.Verify(h => h.HandleAsync(domainEvent, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task PublishAsync_NoHandlersRegistered_CompletesWithoutError()
    {
        var services = new ServiceCollection();
        var dispatcher = CreateDispatcher(services);

        await dispatcher.PublishAsync(new TestEvent("hello")); // must not throw
    }
}
