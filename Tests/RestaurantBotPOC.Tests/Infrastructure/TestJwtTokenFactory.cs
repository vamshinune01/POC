using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace RestaurantBotPOC.Tests.Infrastructure;

/// <summary>
/// Mints JWTs signed with CustomWebApplicationFactory's test secret, matching JwtTokenGenerator's
/// claim shape. Lets tests construct specific claim combinations (e.g. zero tenant_id claims, a
/// tenant_id the caller doesn't actually belong to) that would be awkward to produce through the
/// real registration/login flow.
/// </summary>
public static class TestJwtTokenFactory
{
    public static string CreateToken(Guid userId, string username = "test-user", string? role = null, IEnumerable<Guid>? tenantIds = null)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(ClaimTypes.NameIdentifier, userId.ToString()),
            new(JwtRegisteredClaimNames.UniqueName, username),
            new(JwtRegisteredClaimNames.Email, $"{username}@test.local"),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (!string.IsNullOrEmpty(role))
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        foreach (var tenantId in tenantIds ?? Array.Empty<Guid>())
        {
            claims.Add(new Claim("tenant_id", tenantId.ToString()));
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(CustomWebApplicationFactory.TestJwtSecret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: CustomWebApplicationFactory.TestJwtIssuer,
            audience: CustomWebApplicationFactory.TestJwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
