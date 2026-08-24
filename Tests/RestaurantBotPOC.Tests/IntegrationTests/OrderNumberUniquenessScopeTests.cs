using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Modules.Restaurant.Contracts.DTOs.Cart;
using Modules.Restaurant.Contracts.DTOs.Order;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Regression coverage for a real bug found while generating demo data: OrderNumber generation
/// ("ORD-{date}-{tenant's Nth order that day}", see OrderService.CheckoutAsync) is deliberately
/// per-tenant - BotOrderingService.GetOrderStatusAsync's own doc comment already says order
/// numbers aren't globally unique. But the DB unique index was on OrderNumber alone, not
/// (TenantId, OrderNumber) - so any two tenants placing their first order of the same day both
/// generated "ORD-{date}-0001", and the second tenant's checkout failed outright with a
/// duplicate-key violation. This reproduces it directly - two tenants, each placing their first
/// order of the day - rather than asserting against the index definition.
/// </summary>
public class OrderNumberUniquenessScopeTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public OrderNumberUniquenessScopeTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<(string OrderNumber, bool Success, string Body)> PlaceFirstOrderOfTheDayAsync(string tenantSeedName)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var tenant = await TestDataSeeder.CreateTenantAsync(db, tenantSeedName);
        await TestDataSeeder.CreateRestaurantTenantSettingsAsync(db, tenant.Id);
        var phoneNumber = $"555-8{Guid.NewGuid().ToString("N")[..6]}";
        var customer = await TestDataSeeder.CreateCustomerAsync(db, tenant.Id, phoneNumber: phoneNumber);
        var menuItem = await TestDataSeeder.CreateMenuItemAsync(db, tenant.Id);
        await TestDataSeeder.CreateVerifiedOtpAsync(db, phoneNumber, tenant.Id);

        var client = _factory.CreateClient();

        var addResponse = await client.PostAsJsonAsync("/api/cart/items", new AddToCartRequest
        {
            RestaurantCustomerId = customer.Id,
            MenuItemId = menuItem.Id,
            Quantity = 1
        });
        Assert.True(addResponse.IsSuccessStatusCode, await addResponse.Content.ReadAsStringAsync());

        var checkoutResponse = await client.PostAsJsonAsync("/api/orders/checkout", new CheckoutRequest
        {
            RestaurantCustomerId = customer.Id,
            PaymentMethod = "Cash"
        });
        var body = await checkoutResponse.Content.ReadAsStringAsync();
        var orderNumber = checkoutResponse.IsSuccessStatusCode
            ? (await checkoutResponse.Content.ReadFromJsonAsync<RestaurantBotPOC.Contracts.Common.ApiResponse<OrderResponse>>())!.Data!.OrderNumber
            : string.Empty;

        return (orderNumber, checkoutResponse.IsSuccessStatusCode, body);
    }

    [Fact]
    public async Task TwoTenants_EachPlacingTheirFirstOrderToday_BothSucceed()
    {
        var tenantA = await PlaceFirstOrderOfTheDayAsync("OrderNumber Scope Tenant A");
        var tenantB = await PlaceFirstOrderOfTheDayAsync("OrderNumber Scope Tenant B");

        Assert.True(tenantA.Success, $"Tenant A's first order of the day failed: {tenantA.Body}");
        Assert.True(tenantB.Success, $"Tenant B's first order of the day failed: {tenantB.Body}");

        // Both are independently tenant A/B's own "first order today" - so the same generated
        // order number for each is expected, and exactly what makes the old global-unique index
        // fail on the second one.
        Assert.Equal(tenantA.OrderNumber, tenantB.OrderNumber);
    }
}
