using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using Microsoft.Extensions.Configuration;
using Platform.Infrastructure.Security;
using RestaurantBotPOC.Platform.Core.Entities;
using Xunit;

namespace RestaurantBotPOC.Tests.UnitTests;

/// <summary>
/// Regression coverage for a real bug found while retesting the restaurant-owner portal's API
/// surface: JwtTokenGenerator added a "tenant_id" claim per active TenantMembership, but never
/// added the membership's own Role as a ClaimTypes.Role claim - only User.GlobalRole ("PlatformAdmin"
/// -> "Admin") ever produced a role claim. Every real RestaurantOwner login therefore minted a JWT
/// with zero role claims, which silently 403'd any endpoint using a bare [Authorize(Roles=...)]
/// (e.g. TenantController's class-level attribute) - AuthorizeTenantAttribute-only endpoints were
/// unaffected since that filter re-checks the role from the TenantMembership row in the DB, not
/// from JWT claims, which is exactly why this had gone unnoticed.
/// </summary>
public class JwtTokenGeneratorTests
{
    private static JwtTokenGenerator CreateGenerator()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JwtSettings:Secret"] = "unit-test-only-jwt-signing-secret-not-used-elsewhere",
                ["JwtSettings:Issuer"] = "RestaurantBotPOC",
                ["JwtSettings:Audience"] = "RestaurantBotPOC-Clients",
                ["JwtSettings:ExpiryInMinutes"] = "60"
            })
            .Build();
        return new JwtTokenGenerator(config);
    }

    private static IEnumerable<Claim> DecodeClaims(string token) =>
        new JwtSecurityTokenHandler().ReadJwtToken(token).Claims;

    [Fact]
    public void GenerateToken_UserWithTenantOwnerMembership_IncludesRestaurantOwnerRoleClaim()
    {
        var tenantId = Guid.NewGuid();
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = "owner",
            Email = "owner@test.local",
            GlobalRole = "None",
            TenantMemberships = new List<TenantMembership>
            {
                new() { TenantId = tenantId, Role = "RestaurantOwner", Status = "Active", IsDeleted = false }
            }
        };

        var token = CreateGenerator().GenerateToken(user);
        var claims = DecodeClaims(token).ToList();

        Assert.Contains(claims, c => c.Type == ClaimTypes.Role && c.Value == "RestaurantOwner");
        Assert.Contains(claims, c => c.Type == "tenant_id" && c.Value == tenantId.ToString());
    }

    [Fact]
    public void GenerateToken_InactiveOrDeletedMembership_DoesNotContributeARoleClaim()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = "former-owner",
            Email = "former@test.local",
            GlobalRole = "None",
            TenantMemberships = new List<TenantMembership>
            {
                new() { TenantId = Guid.NewGuid(), Role = "RestaurantOwner", Status = "Inactive", IsDeleted = false },
                new() { TenantId = Guid.NewGuid(), Role = "RestaurantOwner", Status = "Active", IsDeleted = true }
            }
        };

        var token = CreateGenerator().GenerateToken(user);
        var claims = DecodeClaims(token).ToList();

        Assert.DoesNotContain(claims, c => c.Type == ClaimTypes.Role);
        Assert.DoesNotContain(claims, c => c.Type == "tenant_id");
    }

    [Fact]
    public void GenerateToken_PlatformAdmin_StillGetsTheAdminRoleClaim()
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Username = "admin",
            Email = "admin@test.local",
            GlobalRole = "PlatformAdmin",
            TenantMemberships = new List<TenantMembership>()
        };

        var token = CreateGenerator().GenerateToken(user);
        var claims = DecodeClaims(token).ToList();

        Assert.Contains(claims, c => c.Type == ClaimTypes.Role && c.Value == "Admin");
    }
}
