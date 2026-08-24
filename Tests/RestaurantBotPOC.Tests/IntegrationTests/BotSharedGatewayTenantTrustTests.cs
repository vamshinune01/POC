using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Modules.Restaurant.Contracts.DTOs.Bot;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Regression coverage for Fix 2: a shared-gateway bot credential (TenantId == null) previously
/// let a caller claim any tenant directly via request.TenantId, bypassing the dialed-number
/// routing the shared-gateway design depends on.
/// </summary>
public class BotSharedGatewayTenantTrustTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public BotSharedGatewayTenantTrustTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task SharedGatewayCredential_WithDirectTenantId_NoDialedNumber_IsRejected()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Bot Tenant");
        var rawKey = await TestDataSeeder.CreateBotCredentialAsync(db, tenantId: null);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Bot-Api-Key", rawKey);

        var response = await client.PostAsJsonAsync("/api/bot/session/start", new BotSessionRequest
        {
            TenantId = tenant.Id,
            PhoneNumber = "555-9999999",
            Channel = "Chat"
        });
        var body = await response.Content.ReadAsStringAsync();

        Assert.False(response.IsSuccessStatusCode, $"Expected rejection but got {response.StatusCode}: {body}");
        Assert.Contains("DialedPhoneNumber", body);
    }

    [Fact]
    public async Task SharedGatewayCredential_WithDialedPhoneNumber_Succeeds()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Bot Tenant Dialed");
        var dialedNumber = "555-8888888";
        await TestDataSeeder.CreatePhoneMappingAsync(db, dialedNumber, tenant.Id);
        var rawKey = await TestDataSeeder.CreateBotCredentialAsync(db, tenantId: null);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Bot-Api-Key", rawKey);

        var response = await client.PostAsJsonAsync("/api/bot/session/start", new BotSessionRequest
        {
            DialedPhoneNumber = dialedNumber,
            PhoneNumber = "555-9999999",
            Channel = "Chat"
        });
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.IsSuccessStatusCode, $"Expected success but got {response.StatusCode}: {body}");
    }

    [Fact]
    public async Task TenantBoundCredential_WithMatchingTenantId_StillSucceeds()
    {
        // Regression guard: the fix must not break the existing, safe tenant-bound credential path.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Bot Tenant Bound");
        var rawKey = await TestDataSeeder.CreateBotCredentialAsync(db, tenantId: tenant.Id);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Bot-Api-Key", rawKey);

        var response = await client.PostAsJsonAsync("/api/bot/session/start", new BotSessionRequest
        {
            TenantId = tenant.Id,
            PhoneNumber = "555-9999999",
            Channel = "Chat"
        });
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.IsSuccessStatusCode, $"Expected success but got {response.StatusCode}: {body}");
    }
}
