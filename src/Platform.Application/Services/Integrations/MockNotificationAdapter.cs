using System.Linq;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Contracts.Platform;

namespace Platform.Application.Services.Integrations;

/// <summary>
/// Default notification provider (Phase 4 Step 6.4 placeholder), symmetric with
/// <see cref="MockPaymentAdapter"/> - logs instead of sending, and is what a tenant gets
/// automatically until they configure a real provider (Twilio, SendGrid, ...).
/// </summary>
public class MockNotificationAdapter : INotificationAdapter
{
    private readonly ILogger<MockNotificationAdapter> _logger;

    public MockNotificationAdapter(ILogger<MockNotificationAdapter> logger)
    {
        _logger = logger;
    }

    public string ProviderName => "Mock";

    public Task NotifyAsync(
        Guid tenantId, string eventType, IDictionary<string, string> payload, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            "Mock notification: TenantId={TenantId}, EventType={EventType}, Payload={Payload}",
            tenantId, eventType, string.Join(", ", payload.Select(kv => $"{kv.Key}={kv.Value}")));

        return Task.CompletedTask;
    }
}
