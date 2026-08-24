using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Billing;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Covers the platform-admin billing API added to expose the existing (previously unreachable)
/// IBillingService over HTTP, and its accompanying fix: GenerateInvoiceAsync used a tenant-filtered
/// query for usage events, which silently produced a zero-usage invoice whenever the caller had no
/// ambient tenant context - exactly the situation for every real caller of this admin-only endpoint,
/// since an Admin JWT carries no tenant_id claim.
/// </summary>
public class BillingControllerTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly WebApplicationFactory<Program> _factory;

    public BillingControllerTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private HttpClient CreateAdminClient()
    {
        var client = _factory.CreateClient();
        var token = TestJwtTokenFactory.CreateToken(Guid.NewGuid(), role: "Admin");
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {token}");
        return client;
    }

    [Fact]
    public async Task GenerateInvoice_AsAdmin_WithNoAmbientTenantContext_BillsTheTargetTenantsRealUsage()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Billing Tenant Happy Path");

        var periodStart = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        var periodEnd = periodStart.AddDays(30);
        await TestDataSeeder.AssignPricingPlanWithUsageAsync(
            db, tenant.Id, MetricTypes.AiCall, quantity: 42, unitPrice: 0.10m, occurredAt: periodStart.AddDays(5));

        var client = CreateAdminClient(); // Admin JWT carries no tenant_id claim - the exact regression scenario.
        var response = await client.PostAsJsonAsync(
            $"/api/admin/billing/tenants/{tenant.Id}/invoices/generate",
            new GenerateInvoiceRequest { PeriodStart = periodStart, PeriodEnd = periodEnd });

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);

        var invoice = (await response.Content.ReadFromJsonAsync<ApiResponse<InvoiceDto>>())!.Data!;
        Assert.Equal(4.20m, invoice.TotalAmount); // 42 * 0.10 - would be 0 without the fix.
        Assert.Single(invoice.Lines);
        Assert.Equal(MetricTypes.AiCall, invoice.Lines[0].MetricType);
    }

    [Fact]
    public async Task GenerateInvoice_AsRestaurantOwner_Returns403()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Billing Tenant Wrong Role");
        await TestDataSeeder.AssignPricingPlanWithUsageAsync(db, tenant.Id, MetricTypes.ApiRequest, 1, 1m);

        var client = _factory.CreateClient();
        var token = TestJwtTokenFactory.CreateToken(Guid.NewGuid(), role: "RestaurantOwner", tenantIds: new[] { tenant.Id });
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {token}");

        var response = await client.PostAsJsonAsync(
            $"/api/admin/billing/tenants/{tenant.Id}/invoices/generate",
            new GenerateInvoiceRequest { PeriodStart = DateTime.UtcNow.AddDays(-1), PeriodEnd = DateTime.UtcNow });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetInvoicesForTenant_AfterGenerate_ReturnsIt()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Billing Tenant List");
        var periodStart = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc);
        await TestDataSeeder.AssignPricingPlanWithUsageAsync(
            db, tenant.Id, MetricTypes.Message, quantity: 10, unitPrice: 0.05m, occurredAt: periodStart.AddDays(2));

        var client = CreateAdminClient();
        var generateResponse = await client.PostAsJsonAsync(
            $"/api/admin/billing/tenants/{tenant.Id}/invoices/generate",
            new GenerateInvoiceRequest { PeriodStart = periodStart, PeriodEnd = periodStart.AddDays(30) });
        Assert.True(generateResponse.IsSuccessStatusCode, await generateResponse.Content.ReadAsStringAsync());

        var listResponse = await client.GetAsync($"/api/admin/billing/tenants/{tenant.Id}/invoices");
        var list = (await listResponse.Content.ReadFromJsonAsync<ApiResponse<List<InvoiceDto>>>())!.Data!;

        Assert.Single(list);
        Assert.Equal(tenant.Id, list[0].TenantId);
        Assert.Equal(0.50m, list[0].TotalAmount);
    }

    [Fact]
    public async Task GetInvoiceById_UnknownId_Returns404()
    {
        var client = CreateAdminClient();
        var response = await client.GetAsync($"/api/admin/billing/invoices/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
