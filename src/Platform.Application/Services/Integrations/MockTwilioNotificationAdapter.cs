using System.Linq;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Contracts.Platform;

namespace Platform.Application.Services.Integrations;

/// <summary>
/// A "Twilio" notification provider a tenant can select today without any real Twilio account,
/// credentials, or billing - shaped like Twilio's actual response (an "SM..." message SID) so
/// tenant-facing notification logs already look right, but every send is faked locally, exactly
/// like <see cref="MockNotificationAdapter"/>. Swapping in a real TwilioNotificationAdapter later
/// is registering it under the same "Twilio" provider name in DI - PlatformNotificationService,
/// the Integration row, and everything upstream of INotificationAdapter stays untouched.
/// </summary>
public class MockTwilioNotificationAdapter : INotificationAdapter
{
    private readonly ILogger<MockTwilioNotificationAdapter> _logger;

    public MockTwilioNotificationAdapter(ILogger<MockTwilioNotificationAdapter> logger)
    {
        _logger = logger;
    }

    public string ProviderName => "Twilio";

    public Task NotifyAsync(
        Guid tenantId, string eventType, IDictionary<string, string> payload, CancellationToken cancellationToken = default)
    {
        var messageSid = $"SM{Guid.NewGuid():N}";
        _logger.LogInformation(
            "Mock Twilio notification: TenantId={TenantId}, EventType={EventType}, MessageSid={MessageSid}, Payload={Payload}",
            tenantId, eventType, messageSid, string.Join(", ", payload.Select(kv => $"{kv.Key}={kv.Value}")));

        return Task.CompletedTask;
    }
}
