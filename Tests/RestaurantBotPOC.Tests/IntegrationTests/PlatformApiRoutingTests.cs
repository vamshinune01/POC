using System.Net;
using System.Net.Http.Json;
using RestaurantBotPOC.Contracts.DTOs.Auth;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Regression coverage for the module-split (Platform.Api project): proves AuthController's route
/// is actually reachable through the Host's AddApplicationPart wiring, not just that the solution
/// compiles. No existing test previously exercised AuthController or AdminBotCredentialController -
/// those are the only two controllers that ended up purely in Platform.Api, so this is the one test
/// that would have caught a missing/wrong ApplicationPart registration for that assembly.
/// </summary>
public class PlatformApiRoutingTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public PlatformApiRoutingTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Login_RouteIsReachable_ReturnsUnauthorizedNotNotFound()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest
        {
            Email = "nobody@nowhere.invalid",
            Password = "wrong-password"
        });

        // The exact failure code proves the route resolved and ran real logic (bad credentials),
        // not a routing miss - a missing ApplicationPart would produce 404 here instead.
        Assert.NotEqual(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
