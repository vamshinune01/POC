using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Confirms AuthorizeTenantAttribute's claims/membership cross-check - the defense-in-depth that
/// makes TenantResolutionMiddleware's removed header/query trust safe to have removed for staff
/// routes - still enforces tenant boundaries correctly end-to-end, and that JWT-claims-based
/// tenant resolution (the branch that was previously dead code) now works through the reordered
/// pipeline.
/// </summary>
public class AuthorizeTenantAttributeTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public AuthorizeTenantAttributeTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<(User user, Tenant tenant)> CreateUserWithMembershipAsync(RestaurantBotPOCDbContext db, string role)
    {
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Dashboard Test Tenant");

        var user = new User
        {
            Username = $"user-{Guid.NewGuid():N}",
            Email = $"{Guid.NewGuid():N}@test.local",
            PasswordHash = "not-used-in-tests",
            Salt = "not-used-in-tests",
            GlobalRole = "None"
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();

        await TestDataSeeder.CreateTenantMembershipAsync(db, user.Id, tenant.Id, role);

        return (user, tenant);
    }

    [Fact]
    public async Task ForgedTenantIdInRoute_ForUserWithNoMembershipThere_ReturnsForbidden()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var (user, ownTenant) = await CreateUserWithMembershipAsync(db, "RestaurantOwner");
        var otherTenant = await TestDataSeeder.CreateTenantAsync(db, "Other Tenant");

        var token = TestJwtTokenFactory.CreateToken(user.Id, user.Username, tenantIds: new[] { ownTenant.Id });

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // User only belongs to ownTenant, but requests otherTenant's dashboard via the route.
        var response = await client.GetAsync($"/api/dashboard/{otherTenant.Id}/summary");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task LegitimateTenantAccess_WithMatchingMembership_IsNotBlockedByTenantBoundary()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();

        var (user, tenant) = await CreateUserWithMembershipAsync(db, "RestaurantOwner");

        // Token carries the tenant_id claim purely from real membership data - no X-Tenant-Id
        // header is sent at all. This proves JWT-claims-based tenant resolution (previously dead
        // code in TenantResolutionMiddleware, since it ran before UseAuthentication()) now works.
        var token = TestJwtTokenFactory.CreateToken(user.Id, user.Username, tenantIds: new[] { tenant.Id });

        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync($"/api/dashboard/{tenant.Id}/summary");

        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
