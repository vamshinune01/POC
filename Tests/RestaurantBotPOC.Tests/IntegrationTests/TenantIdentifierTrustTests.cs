using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Modules.Restaurant.Contracts.DTOs.Cart;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Regression coverage for the tenant-identifier-trust fix. Frozen architecture rule
/// (01_Frozen_Architecture_v2.0.md §9): "Client-supplied tenant identifiers are never
/// authoritative." Before the fix, TenantResolutionMiddleware trusted the X-Tenant-Id header/
/// tenantId query string unconditionally, which caused guest-facing services' own DB-verified
/// tenant resolution (e.g. CartService.EnsureTenantContextFromCustomerAsync) to be silently
/// skipped whenever a tenant context was already (wrongly) set.
/// </summary>
public class TenantIdentifierTrustTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public TenantIdentifierTrustTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task AnonymousCartRequest_WithForgedTenantHeader_StillResolvesRealCustomerTenant()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var tenantA = await TestDataSeeder.CreateTenantAsync(db, "Tenant A");
        var tenantB = await TestDataSeeder.CreateTenantAsync(db, "Tenant B");
        var customer = await TestDataSeeder.CreateCustomerAsync(db, tenantA.Id);
        var menuItem = await TestDataSeeder.CreateMenuItemAsync(db, tenantA.Id);
        await TestDataSeeder.CreateVerifiedOtpAsync(db, customer.PhoneNumber, tenantA.Id);

        var client = _factory.CreateClient();

        // Anonymous request: legitimate customer/menu item both belong to tenant A, but the
        // caller forges an X-Tenant-Id header pointing at tenant B. This header must have no
        // effect - the request should resolve and succeed under tenant A, the customer's real
        // tenant, exactly as it would with no header at all.
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/cart/items")
        {
            Content = JsonContent.Create(new AddToCartRequest
            {
                RestaurantCustomerId = customer.Id,
                MenuItemId = menuItem.Id,
                Quantity = 1
            })
        };
        request.Headers.Add("X-Tenant-Id", tenantB.Id.ToString());

        var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.IsSuccessStatusCode, $"Expected success but got {response.StatusCode}: {body}");

        // Confirm the cart was actually persisted under tenant A, not tenant B.
        using var verifyScope = _factory.Services.CreateScope();
        var verifyDb = verifyScope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var cart = await verifyDb.Carts.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.RestaurantCustomerId == customer.Id);

        Assert.NotNull(cart);
        Assert.Equal(tenantA.Id, cart!.TenantId);
    }

    [Fact]
    public async Task AnonymousRequest_WithNoTenantHeaderAtAll_StillResolvesCorrectly()
    {
        // Control case: same flow with no X-Tenant-Id header present at all, to confirm the fix
        // didn't just move the bug - the legitimate no-header path must keep working.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var tenantA = await TestDataSeeder.CreateTenantAsync(db, "Tenant A Control");
        var customer = await TestDataSeeder.CreateCustomerAsync(db, tenantA.Id);
        var menuItem = await TestDataSeeder.CreateMenuItemAsync(db, tenantA.Id);
        await TestDataSeeder.CreateVerifiedOtpAsync(db, customer.PhoneNumber, tenantA.Id);

        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/cart/items", new AddToCartRequest
        {
            RestaurantCustomerId = customer.Id,
            MenuItemId = menuItem.Id,
            Quantity = 1
        });
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.IsSuccessStatusCode, $"Expected success but got {response.StatusCode}: {body}");
    }
}
