using System.Collections.Generic;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Modules.Restaurant.Contracts.DTOs.Customer;
using RestaurantBotPOC.Persistence.Context;
using RestaurantBotPOC.Tests.Infrastructure;
using Xunit;

namespace RestaurantBotPOC.Tests.IntegrationTests;

/// <summary>
/// Regression coverage for Fix 3: the hardcoded OTP bypass code ("123456") previously verified
/// unconditionally for any phone/tenant, with no config gate at all.
/// </summary>
public class OtpBypassGateTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public OtpBypassGateTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task BypassCode_WithFlagAbsent_Fails()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Otp Bypass Off Tenant");

        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/customer/otp/verify", new VerifyOtpRequest
        {
            PhoneNumber = "555-7777777",
            TenantId = tenant.Id,
            OtpCode = "123456"
        });

        Assert.False(response.IsSuccessStatusCode);
    }

    [Fact]
    public async Task BypassCode_WithFlagExplicitlyEnabled_Succeeds()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<RestaurantBotPOCDbContext>();
        var tenant = await TestDataSeeder.CreateTenantAsync(db, "Otp Bypass On Tenant");

        var enabledFactory = _factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["OtpSettings:AllowTestBypassCode"] = "true"
                });
            });
        });
        var client = enabledFactory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/customer/otp/verify", new VerifyOtpRequest
        {
            PhoneNumber = "555-7777778",
            TenantId = tenant.Id,
            OtpCode = "123456"
        });
        var body = await response.Content.ReadAsStringAsync();

        Assert.True(response.IsSuccessStatusCode, $"Expected success but got {response.StatusCode}: {body}");
    }
}
