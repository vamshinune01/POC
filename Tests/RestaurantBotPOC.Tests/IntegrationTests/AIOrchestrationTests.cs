using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Bot;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Phase 3 Step 5.4: proves the AI orchestration mechanism (conversation context, tool registry,
/// tenant-scoped tool invocation) actually works end-to-end via POST /api/bot/converse, not just
/// that the contracts compile.
/// </summary>
public class AIOrchestrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AIOrchestrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Converse_WithUnrecognizedMessage_ReturnsAvailableTools()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "AI Tenant Discover");
        var rawKey = await TestDataSeeder.CreateBotCredentialAsync(db, tenantId: tenant.Id);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Bot-Api-Key", rawKey);

        var response = await client.PostAsJsonAsync("/api/bot/converse", new AIConverseRequest
        {
            Message = "hi, what can you do?"
        });
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.IsSuccessStatusCode, $"Expected success but got {response.StatusCode}: {body}");
        Assert.Contains("search_menu", body);
        Assert.Contains("add_to_cart", body);
        Assert.Contains("create_order", body);
    }

    [Fact]
    public async Task Converse_WithSearchMenuTool_InvokesToolAndFindsSeededItem()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "AI Tenant Search");
        await TestDataSeeder.CreateMenuItemAsync(db, tenant.Id); // seeded as "Test Item"
        var rawKey = await TestDataSeeder.CreateBotCredentialAsync(db, tenantId: tenant.Id);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Bot-Api-Key", rawKey);

        var toolMessage = JsonSerializer.Serialize(new { tool = "search_menu", arguments = new { query = "test" } });
        var response = await client.PostAsJsonAsync("/api/bot/converse", new AIConverseRequest
        {
            Message = toolMessage
        });
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.IsSuccessStatusCode, $"Expected success but got {response.StatusCode}: {body}");
        var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<AIConverseResponse>>();
        Assert.NotNull(envelope?.Data);
        Assert.Contains("Test Item", envelope!.Data!.Message);
        Assert.Contains("\"success\":true", envelope.Data.Message);
    }

    [Fact]
    public async Task Converse_WithMismatchedTenantId_IsRejected()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var boundTenant = await TestDataSeeder.CreateTenantAsync(db, "AI Tenant Bound");
        var otherTenant = await TestDataSeeder.CreateTenantAsync(db, "AI Tenant Other");
        var rawKey = await TestDataSeeder.CreateBotCredentialAsync(db, tenantId: boundTenant.Id);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Bot-Api-Key", rawKey);

        var response = await client.PostAsJsonAsync("/api/bot/converse", new AIConverseRequest
        {
            TenantId = otherTenant.Id,
            Message = "hello"
        });
        var body = await response.Content.ReadAsStringAsync();

        Assert.False(response.IsSuccessStatusCode, $"Expected rejection but got {response.StatusCode}: {body}");
        Assert.Contains("does not match", body);
    }

    [Fact]
    public async Task Converse_WithAddToCartTool_ForAnotherTenantsCustomer_DoesNotSucceed()
    {
        // Adversarial coverage in the spirit of Workstream 6: a tenant-bound bot credential must
        // not be able to add items to a different tenant's customer's cart via the AI tool path.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var ownTenant = await TestDataSeeder.CreateTenantAsync(db, "AI Tenant Own");
        var otherTenant = await TestDataSeeder.CreateTenantAsync(db, "AI Tenant Victim");
        var otherCustomer = await TestDataSeeder.CreateCustomerAsync(db, otherTenant.Id);
        var otherMenuItem = await TestDataSeeder.CreateMenuItemAsync(db, otherTenant.Id);
        var rawKey = await TestDataSeeder.CreateBotCredentialAsync(db, tenantId: ownTenant.Id);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Bot-Api-Key", rawKey);

        var toolMessage = JsonSerializer.Serialize(new
        {
            tool = "add_to_cart",
            arguments = new { restaurantCustomerId = otherCustomer.Id, menuItemId = otherMenuItem.Id, quantity = 1 }
        });
        var response = await client.PostAsJsonAsync("/api/bot/converse", new AIConverseRequest
        {
            Message = toolMessage
        });

        Assert.True(response.IsSuccessStatusCode); // orchestrator always returns 200; failure is in the envelope
        var envelope = await response.Content.ReadFromJsonAsync<ApiResponse<AIConverseResponse>>();
        using var toolResult = JsonDocument.Parse(envelope!.Data!.Message);
        Assert.False(toolResult.RootElement.GetProperty("success").GetBoolean());
    }
}
