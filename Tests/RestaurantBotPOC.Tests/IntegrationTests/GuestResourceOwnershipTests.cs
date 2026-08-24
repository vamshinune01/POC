using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Modules.Restaurant.Contracts.DTOs.Cart;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Core regression suite for Fix 4 (IDOR). Before the fix, any caller who knew/guessed another
/// customer's RestaurantCustomerId/cartItemId/orderId could read or mutate that customer's cart,
/// order, or profile - "this GUID exists within the resolved tenant" was the only check. Now
/// every such method requires the target customer's phone number to have a currently verified
/// OTP session (IOtpService.IsPhoneVerifiedAsync), which an attacker who doesn't control that
/// phone cannot obtain.
/// </summary>
public class GuestResourceOwnershipTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public GuestResourceOwnershipTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task VerifiedCustomer_CanAccessOwnCart()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Ownership Tenant A");
        var customer = await TestDataSeeder.CreateCustomerAsync(db, tenant.Id, phoneNumber: "555-1000001");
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

        var getResponse = await client.GetAsync($"/api/cart/{customer.Id}");
        Assert.True(getResponse.IsSuccessStatusCode, await getResponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task UnverifiedCustomer_CannotAccessOwnCart()
    {
        // Control case: even the customer's own GUID isn't sufficient without a verified session.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Ownership Tenant Unverified");
        var customer = await TestDataSeeder.CreateCustomerAsync(db, tenant.Id, phoneNumber: "555-1000002");
        var menuItem = await TestDataSeeder.CreateMenuItemAsync(db, tenant.Id);
        // Deliberately no CreateVerifiedOtpAsync call.

        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/cart/items", new AddToCartRequest
        {
            RestaurantCustomerId = customer.Id,
            MenuItemId = menuItem.Id,
            Quantity = 1
        });

        Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task Caller_CannotAddToAnotherCustomersCart_EvenKnowingTheirGuid()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Ownership Tenant B");
        var customerA = await TestDataSeeder.CreateCustomerAsync(db, tenant.Id, phoneNumber: "555-2000001");
        var customerB = await TestDataSeeder.CreateCustomerAsync(db, tenant.Id, phoneNumber: "555-2000002");
        var menuItem = await TestDataSeeder.CreateMenuItemAsync(db, tenant.Id);
        // Only customer A's phone is verified - customer B's is not.
        await TestDataSeeder.CreateVerifiedOtpAsync(db, customerA.PhoneNumber, tenant.Id);

        var client = _factory.CreateClient();

        // Attempt to add to customer B's cart, using B's real (known/guessed) GUID.
        var response = await client.PostAsJsonAsync("/api/cart/items", new AddToCartRequest
        {
            RestaurantCustomerId = customerB.Id,
            MenuItemId = menuItem.Id,
            Quantity = 1
        });

        Assert.False(response.IsSuccessStatusCode, "Customer B's cart must not be reachable without customer B's phone being verified.");
    }

    [Fact]
    public async Task Caller_CannotReadAnotherCustomersProfile_EvenKnowingTheirGuid()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Ownership Tenant C");
        var customerA = await TestDataSeeder.CreateCustomerAsync(db, tenant.Id, phoneNumber: "555-3000001");
        var customerB = await TestDataSeeder.CreateCustomerAsync(db, tenant.Id, phoneNumber: "555-3000002");
        await TestDataSeeder.CreateVerifiedOtpAsync(db, customerA.PhoneNumber, tenant.Id);

        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/customer/{customerB.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task VerifiedCustomer_CanReadOwnProfile()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Ownership Tenant D");
        var customer = await TestDataSeeder.CreateCustomerAsync(db, tenant.Id, phoneNumber: "555-4000001");
        await TestDataSeeder.CreateVerifiedOtpAsync(db, customer.PhoneNumber, tenant.Id);

        var client = _factory.CreateClient();

        var response = await client.GetAsync($"/api/customer/{customer.Id}");

        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }
}
