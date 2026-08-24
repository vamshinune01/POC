using System.Net.Http.Json;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Tenant;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Regression coverage for a real bug found while generating demo data: TenantService merges
/// RestaurantTenantSettings onto an already-built TenantResponse/TenantDto (to combine the
/// platform Tenant fields with the restaurant-specific settings fields into one API shape). Without
/// explicitly ignoring Id on that merge mapping, AutoMapper's by-name convention silently
/// overwrote the correct Tenant.Id with RestaurantTenantSettings' own (unrelated) Id - every tenant
/// response's "id" field pointed at the wrong record, even though the row itself was created
/// correctly. Caught via a live create-then-verify-in-DB test, not a static mapping assertion.
/// </summary>
public class TenantResponseIntegrityTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public TenantResponseIntegrityTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task CreateTenant_ResponseId_MatchesTheActuallyCreatedTenant()
    {
        var client = _factory.CreateClient();
        var adminToken = TestJwtTokenFactory.CreateToken(Guid.NewGuid(), role: "Admin");
        client.DefaultRequestHeaders.Add("Authorization", $"Bearer {adminToken}");

        var response = await client.PostAsJsonAsync("/api/tenants", new CreateTenantRequest
        {
            Name = $"Mapping Integrity Test {Guid.NewGuid():N}",
            Slug = $"mapping-integrity-{Guid.NewGuid():N}",
            PhoneNumber = "555-000-0000",
            Email = "mapping-integrity@test.local",
            Currency = "USD",
            Status = "Active",
            IsActive = true,
            TaxPercentage = 8.0m
        });
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, body);

        var created = (await response.Content.ReadFromJsonAsync<ApiResponse<TenantResponse>>())!.Data!;

        // The actual regression: fetch by the id the create response claims is correct. If Id got
        // overwritten with RestaurantTenantSettings' own Id, this 404s (or returns a different
        // tenant) instead of finding the one we just created.
        var getResponse = await client.GetAsync($"/api/tenants/{created.Id}");
        var getBody = await getResponse.Content.ReadAsStringAsync();
        Assert.True(getResponse.IsSuccessStatusCode, $"GET by the id CreateTenant returned failed: {getBody}");

        var fetched = (await getResponse.Content.ReadFromJsonAsync<ApiResponse<TenantResponse>>())!.Data!;
        Assert.Equal(created.Name, fetched.Name);
        Assert.Equal(created.Id, fetched.Id);
    }
}
