using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Order;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Regression coverage for a real bug found while retesting the restaurant-owner portal's API
/// surface: GET /api/orders/manage/{id} delegated to IOrderService.GetOrderByIdAsync, which
/// enforces the order's own CUSTOMER being phone/OTP-verified - a customer-self-service IDOR
/// guard that has nothing to do with this endpoint's caller (a RestaurantOwner already authorized
/// for this order's tenant by AuthorizeTenantAttribute). Since OTP verification is a live,
/// ephemeral session state rather than something persisted permanently per customer, this made the
/// endpoint 404 for essentially every real order. Fixed to delegate to
/// IDashboardService.GetOrderDetailAsync instead, which only checks tenant ownership.
/// </summary>
public class OrderManagementControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly WebApplicationFactory<Program> _factory;

    public OrderManagementControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetManagementDetails_CustomerNeverPhoneVerified_StillReturnsOrderToTheOwner()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Order Mgmt Tenant");
        var customer = await TestDataSeeder.CreateCustomerAsync(db, tenant.Id); // deliberately never OTP-verified
        var order = await TestDataSeeder.CreateOrderAsync(db, tenant.Id, customer.Id);

        var user = await TestDataSeeder.CreateUserAsync(db);
        await TestDataSeeder.CreateTenantMembershipAsync(db, user.Id, tenant.Id, "RestaurantOwner");
        var token = TestJwtTokenFactory.CreateToken(user.Id, role: "RestaurantOwner", tenantIds: new[] { tenant.Id });

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {token}");

        var response = await client.GetAsync($"/api/orders/manage/{order.Id}");
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);

        var dto = (await response.Content.ReadFromJsonAsync<ApiResponse<OrderDto>>())!.Data!;
        Assert.Equal(order.Id, dto.Id);
    }

    [Fact]
    public async Task GetManagementDetails_OrderBelongsToAnotherTenant_Returns403()
    {
        // AuthorizeTenantAttribute resolves the order's real owning tenant via its own DB lookup
        // before this action ever runs, then checks it against the caller's tenant_id claim(s) -
        // so a mismatch is rejected at the authorization-filter layer (403), never reaching the
        // controller/DashboardService code this test file otherwise exercises.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var ownedTenant = await TestDataSeeder.CreateTenantAsync(db, "Owner's Own Tenant");
        var otherTenant = await TestDataSeeder.CreateTenantAsync(db, "A Different Tenant");
        var otherCustomer = await TestDataSeeder.CreateCustomerAsync(db, otherTenant.Id);
        var otherOrder = await TestDataSeeder.CreateOrderAsync(db, otherTenant.Id, otherCustomer.Id);

        var user = await TestDataSeeder.CreateUserAsync(db);
        await TestDataSeeder.CreateTenantMembershipAsync(db, user.Id, ownedTenant.Id, "RestaurantOwner");
        var token = TestJwtTokenFactory.CreateToken(user.Id, role: "RestaurantOwner", tenantIds: new[] { ownedTenant.Id });

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {token}");

        var response = await client.GetAsync($"/api/orders/manage/{otherOrder.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
