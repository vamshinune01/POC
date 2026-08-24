using System.Net.Http.Json;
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
/// Covers the one NotificationService call site OrderCreatedDomainEventTests doesn't: issue
/// reporting. Both call sites now read tenant context from ITenantContext rather than taking it as
/// a parameter (see NotificationService), which only works if that context is actually established
/// by the time the call happens - this proves it holds for CustomerIssueService.ReportIssueAsync,
/// not just for checkout.
/// </summary>
public class NotificationServiceTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public NotificationServiceTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ReportIssue_EstablishesTenantContextForNotification_Succeeds()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Notification Issue Tenant");
        await TestDataSeeder.CreateRestaurantTenantSettingsAsync(db, tenant.Id);
        var phoneNumber = "555-7000001";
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
        var checkoutBody = await checkoutResponse.Content.ReadAsStringAsync();
        Assert.True(checkoutResponse.IsSuccessStatusCode, checkoutBody);

        var order = (await checkoutResponse.Content.ReadFromJsonAsync<ApiResponse<OrderResponse>>())!.Data!;

        // A fresh client call = fresh request scope = ITenantContext starts unset again here,
        // exactly like the real anonymous customer-facing endpoint - this is the case
        // CustomerIssueService resolves via FindIgnoringTenantScopeAsync before notifying.
        var issueResponse = await client.PostAsJsonAsync("/api/orders/issues", new ReportIssueRequest
        {
            OrderId = order.OrderId,
            PhoneNumber = phoneNumber,
            Description = "Order arrived cold."
        });
        var issueBody = await issueResponse.Content.ReadAsStringAsync();

        Assert.True(issueResponse.IsSuccessStatusCode, issueBody);
    }
}
