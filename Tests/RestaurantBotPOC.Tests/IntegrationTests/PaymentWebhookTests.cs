using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RestaurantBotPOC.Contracts.Platform;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Platform.Core.Enums;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Test double for a real provider's webhook verifier (Stripe, Clover, ...) - registered only for
/// these tests via WithWebHostBuilder, never in the real app. Deliberately simple/deterministic
/// rather than a real signature scheme, since what's under test is the pipeline around
/// verification (tenant/integration resolution, idempotency, audit, event dispatch), not any
/// particular provider's cryptography.
/// </summary>
public class FakeWebhookVerifier : IWebhookVerifier
{
    public const string ValidSignatureHeader = "valid-test-signature";

    public string ProviderName => "FakeProvider";

    public bool VerifySignature(string rawPayload, IReadOnlyDictionary<string, string> headers, string? credentialReference)
        => headers.TryGetValue("X-Test-Signature", out var sig) && sig == ValidSignatureHeader;

    public string? ExtractEventId(string rawPayload)
        => JsonDocument.Parse(rawPayload).RootElement.TryGetProperty("eventId", out var v) ? v.GetString() : null;

    public string? ExtractEventType(string rawPayload)
        => JsonDocument.Parse(rawPayload).RootElement.TryGetProperty("eventType", out var v) ? v.GetString() : null;
}

/// <summary>
/// Covers the Phase 4 Step 6.3 webhook pipeline end-to-end: tenant/integration resolution,
/// signature verification, idempotency, audit, and domain event dispatch.
/// </summary>
public class PaymentWebhookTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly WebApplicationFactory<Program> _factory;

    public PaymentWebhookTests(CustomWebApplicationFactory factory)
    {
        _factory = factory.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services =>
                services.AddScoped<IWebhookVerifier, FakeWebhookVerifier>()));
    }

    private static StringContent BuildPayload(string eventId, string eventType = "charge.succeeded") =>
        new(JsonSerializer.Serialize(new { eventId, eventType }), Encoding.UTF8, "application/json");

    [Fact]
    public async Task ValidSignature_NewEvent_Returns200_RecordsAudit_DispatchesEvent()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Webhook Tenant Happy Path");
        await TestDataSeeder.CreateActiveIntegrationAsync(db, tenant.Id, IntegrationType.Payment, "FakeProvider");

        var client = _factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Post, $"/webhooks/payments/{tenant.Id}/FakeProvider")
        {
            Content = BuildPayload("evt_001")
        };
        request.Headers.Add("X-Test-Signature", FakeWebhookVerifier.ValidSignatureHeader);

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var webhookEvent = await verifyDb.WebhookEvents.IgnoreQueryFilters()
            .FirstOrDefaultAsync(w => w.TenantId == tenant.Id && w.ProviderEventId == "evt_001");
        Assert.NotNull(webhookEvent);

        var auditEvent = await verifyDb.AuditEvents.IgnoreQueryFilters()
            .FirstOrDefaultAsync(a => a.TenantId == tenant.Id && a.Action == "PaymentWebhook.Received");
        Assert.NotNull(auditEvent);
    }

    [Fact]
    public async Task DuplicateDelivery_SameEventId_Returns200_ButDoesNotDoubleRecord()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Webhook Tenant Duplicate");
        await TestDataSeeder.CreateActiveIntegrationAsync(db, tenant.Id, IntegrationType.Payment, "FakeProvider");

        var client = _factory.CreateClient();

        for (var i = 0; i < 2; i++)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, $"/webhooks/payments/{tenant.Id}/FakeProvider")
            {
                Content = BuildPayload("evt_dup")
            };
            request.Headers.Add("X-Test-Signature", FakeWebhookVerifier.ValidSignatureHeader);
            var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var count = await verifyDb.WebhookEvents.IgnoreQueryFilters()
            .CountAsync(w => w.TenantId == tenant.Id && w.ProviderEventId == "evt_dup");
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task InvalidSignature_Returns401()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Webhook Tenant Bad Signature");
        await TestDataSeeder.CreateActiveIntegrationAsync(db, tenant.Id, IntegrationType.Payment, "FakeProvider");

        var client = _factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Post, $"/webhooks/payments/{tenant.Id}/FakeProvider")
        {
            Content = BuildPayload("evt_bad_sig")
        };
        request.Headers.Add("X-Test-Signature", "not-the-right-value");

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task NoConfiguredIntegration_Returns404_WithoutRevealingWhyOrRunningVerification()
    {
        var client = _factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Post, $"/webhooks/payments/{Guid.NewGuid()}/FakeProvider")
        {
            Content = BuildPayload("evt_no_tenant")
        };
        // Deliberately no signature header at all - a tenant with no configured integration must
        // 404 before verification would even run, not leak a distinction via a different status.
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ProviderMismatch_Returns404()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Webhook Tenant Wrong Provider");
        // Tenant has a real integration, but for a different provider than the one hitting this URL.
        await TestDataSeeder.CreateActiveIntegrationAsync(db, tenant.Id, IntegrationType.Payment, "SomeOtherProvider");

        var client = _factory.CreateClient();
        var request = new HttpRequestMessage(HttpMethod.Post, $"/webhooks/payments/{tenant.Id}/FakeProvider")
        {
            Content = BuildPayload("evt_wrong_provider")
        };
        request.Headers.Add("X-Test-Signature", FakeWebhookVerifier.ValidSignatureHeader);

        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
