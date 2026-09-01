using System.IdentityModel.Tokens.Jwt;
using RestaurantBotPOC.Platform.Core.Entities;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Platform.Application.Interfaces;

namespace Platform.Infrastructure.Security;

/// <summary>
/// Generates JSON Web Tokens (JWT) for authenticated users.
/// </summary>
public class JwtTokenGenerator : IJwtTokenGenerator
{
    private readonly IConfiguration _configuration;

    public JwtTokenGenerator(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public string GenerateToken(User user)
    {
        var secret = _configuration["JwtSettings:Secret"] 
                     ?? throw new InvalidOperationException("JWT Secret key is missing from configuration.");
        var issuer = _configuration["JwtSettings:Issuer"];
        var audience = _configuration["JwtSettings:Audience"];
        var expiryMinutesStr = _configuration["JwtSettings:ExpiryInMinutes"] ?? "60";
        
        if (!double.TryParse(expiryMinutesStr, out var expiryMinutes))
        {
            expiryMinutes = 60.0;
        }

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.UniqueName, user.Username),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        if (!string.IsNullOrEmpty(user.GlobalRole) && user.GlobalRole != "None")
        {
            if (user.GlobalRole == "PlatformAdmin")
            {
                claims.Add(new Claim(ClaimTypes.Role, "Admin"));
            }
            else
            {
                claims.Add(new Claim(ClaimTypes.Role, user.GlobalRole));
            }
        }

        if (user.TenantMemberships != null)
        {
            var addedRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var membership in user.TenantMemberships.Where(m => m.Status == "Active" && !m.IsDeleted))
            {
                claims.Add(new Claim("tenant_id", membership.TenantId.ToString()));

                // Without this, a tenant-scoped role (e.g. "RestaurantOwner") only ever lived in
                // the TenantMembership row itself - AuthorizeTenantAttribute re-checks it there on
                // every request regardless, but a bare [Authorize(Roles = "RestaurantOwner")] (no
                // AuthorizeTenant involved, e.g. TenantController's class-level attribute) has
                // nothing to check against and 403s every real tenant-owner login.
                if (!string.IsNullOrWhiteSpace(membership.Role) && addedRoles.Add(membership.Role))
                {
                    claims.Add(new Claim(ClaimTypes.Role, membership.Role));
                }
            }
        }

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
