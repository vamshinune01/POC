using System;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Modules.Restaurant.Contracts.DTOs.BotCredential;
using Modules.Restaurant.Contracts.DTOs.Menu;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Regression coverage for Fix 5: AuthorizeTenantAttribute previously prioritized ambient
/// ITenantContext (the caller's own JWT tenant) over an explicit request target (route
/// {tenantId}, or a DTO implementing IHaveTenantId) whenever ambient context was already set -
/// which, after the earlier TenantResolutionMiddleware fix, is now the common case for any
/// single-tenant caller. That meant the attribute validated the caller's own (always-true) tenant
/// while the controller/service acted on a different, unvalidated target from the request itself.
/// </summary>
public class AuthorizeTenantTargetResolutionTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AuthorizeTenantTargetResolutionTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<(string token, Platform.Core.Entities.Tenant ownTenant)> CreateOwnerAsync(RestaurantBotPOCDbContext db)
    {
        var ownTenant = await TestDataSeeder.CreateTenantAsync(db, "Owner's Own Tenant");

        var user = new User
        {
            Username = $"owner-{Guid.NewGuid():N}",
            Email = $"{Guid.NewGuid():N}@test.local",
            PasswordHash = "not-used-in-tests",
            Salt = "not-used-in-tests",
            GlobalRole = "None"
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        await TestDataSeeder.CreateTenantMembershipAsync(db, user.Id, ownTenant.Id, "RestaurantOwner");

        var token = TestJwtTokenFactory.CreateToken(user.Id, user.Username, tenantIds: new[] { ownTenant.Id });
        return (token, ownTenant);
    }

    [Fact]
    public async Task CreateMenuCategory_WithTenantIdInBody_PointingAtAnotherTenant_IsForbidden()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var (token, _) = await CreateOwnerAsync(db);
        var otherTenant = await TestDataSeeder.CreateTenantAsync(db, "Other Tenant For Category");

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsJsonAsync("/api/menucategories", new CreateMenuCategoryRequest
        {
            TenantId = otherTenant.Id,
            Name = "Sneaky Category"
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateMenuCategory_WithTenantIdMatchingOwnTenant_Succeeds()
    {
        // Regression guard: the fix must not break the legitimate case.
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var (token, ownTenant) = await CreateOwnerAsync(db);

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsJsonAsync("/api/menucategories", new CreateMenuCategoryRequest
        {
            TenantId = ownTenant.Id,
            Name = "Legitimate Category"
        });
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.IsSuccessStatusCode, $"Expected success but got {response.StatusCode}: {body}");
    }

    [Fact]
    public async Task CreateBotCredential_ForAnotherTenantRoute_IsForbidden()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var (token, _) = await CreateOwnerAsync(db);
        var otherTenant = await TestDataSeeder.CreateTenantAsync(db, "Other Tenant For Bot Credential");

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsJsonAsync($"/api/tenants/{otherTenant.Id}/bot-credentials", new CreateBotCredentialRequest
        {
            Label = "Sneaky Credential"
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
