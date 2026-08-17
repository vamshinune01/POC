using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Regression coverage for Fix 1: TenantController.GetAll/Create previously let any authenticated
/// RestaurantOwner (not just Admin) list every tenant's data or create new tenants.
/// </summary>
public class TenantControllerAuthorizationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public TenantControllerAuthorizationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task GetAll_AsRestaurantOwner_IsForbidden()
    {
        var token = TestJwtTokenFactory.CreateToken(Guid.NewGuid(), role: "RestaurantOwner");
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/api/tenants");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Create_AsRestaurantOwner_IsForbidden()
    {
        var token = TestJwtTokenFactory.CreateToken(Guid.NewGuid(), role: "RestaurantOwner");
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.PostAsJsonAsync("/api/tenants", new { name = "Attempted Tenant", slug = "attempted-tenant" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_AsAdmin_IsNotBlockedByAuthorization()
    {
        var token = TestJwtTokenFactory.CreateToken(Guid.NewGuid(), role: "Admin");
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/api/tenants");

        Assert.NotEqual(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
