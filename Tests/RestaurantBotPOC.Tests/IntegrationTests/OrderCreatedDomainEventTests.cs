using System.Linq;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Cart;
using Modules.Restaurant.Contracts.DTOs.Order;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Proves the OrderCreated domain event fires end-to-end through a real checkout - not just in
/// isolation against mocked handlers (DomainEventDispatcherTests covers that separately).
/// AuditEvents and UsageEvents have been sitting empty since Phase 3; this is their first real
/// data.
/// </summary>
public class OrderCreatedDomainEventTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public OrderCreatedDomainEventTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Checkout_RecordsAuditEventAndUsageEvent_ForTheCreatedOrder()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Domain Event Tenant");
        await TestDataSeeder.CreateRestaurantTenantSettingsAsync(db, tenant.Id);
        var customer = await TestDataSeeder.CreateCustomerAsync(db, tenant.Id, phoneNumber: "555-6000001");
        var menuItem = await TestDataSeeder.CreateMenuItemAsync(db, tenant.Id);
        await TestDataSeeder.CreateVerifiedOtpAsync(db, customer.PhoneNumber, tenant.Id);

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
        var checkoutBody = await checkoutResponse.Content.ReadAsStringAsync();
        Assert.True(checkoutResponse.IsSuccessStatusCode, checkoutBody);

        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var auditEvent = await verifyDb.AuditEvents
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(a => a.TenantId == tenant.Id && a.Action == "Order.Created");
        Assert.NotNull(auditEvent);

        var usageEvent = await verifyDb.UsageEvents
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.TenantId == tenant.Id && u.MetricType == MetricTypes.OrderPlaced);
        Assert.NotNull(usageEvent);
    }
}
