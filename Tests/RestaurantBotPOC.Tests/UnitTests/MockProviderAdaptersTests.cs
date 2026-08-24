using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Platform.Application.Services.Integrations;
using Xunit;

namespace RestaurantBotPOC.Tests.UnitTests;

/// <summary>
/// Pure unit tests for the "Stripe"/"Twilio"-shaped mock adapters - confirms each fakes a
/// successful call while returning provider name and reference formats consistent with the real
/// provider, since that's the only thing tenant-facing code should ever notice about them.
/// </summary>
public class MockProviderAdaptersTests
{
    [Fact]
    public async Task MockStripePaymentAdapter_ChargeAsync_SucceedsWithAStripeShapedReference()
    {
        var adapter = new MockStripePaymentAdapter(NullLogger<MockStripePaymentAdapter>.Instance);

        var result = await adapter.ChargeAsync(
            Guid.NewGuid(), 14.99m, "usd", new Dictionary<string, string>(), CancellationToken.None);

        Assert.Equal("Stripe", adapter.ProviderName);
        Assert.True(result.Succeeded);
        Assert.StartsWith("pi_", result.ProviderReference);
        Assert.Null(result.FailureReason);
    }

    [Fact]
    public async Task MockTwilioNotificationAdapter_NotifyAsync_CompletesWithoutError()
    {
        var adapter = new MockTwilioNotificationAdapter(NullLogger<MockTwilioNotificationAdapter>.Instance);

        await adapter.NotifyAsync(
            Guid.NewGuid(), "OrderPlaced", new Dictionary<string, string> { ["orderNumber"] = "1001" }, CancellationToken.None);

        Assert.Equal("Twilio", adapter.ProviderName);
    }
}
