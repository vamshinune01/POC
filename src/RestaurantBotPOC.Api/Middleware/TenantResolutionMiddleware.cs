using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Api.Middleware;

/// <summary>
/// Resolves TenantId from the authenticated caller's JWT claims and registers it to
/// ITenantContext. Must run after UseAuthentication() so context.User is populated.
///
/// Deliberately does NOT trust a client-supplied X-Tenant-Id header, tenantId query string, or
/// route value - per the frozen architecture (01_Frozen_Architecture_v2.0.md §9): "Client-supplied
/// tenant identifiers are never authoritative." Those branches previously existed here and created
/// a real bypass: several guest-facing services (CartService, OrderService, etc.) only resolve
/// tenant from a DB-verified source (e.g. the RestaurantCustomer's real TenantId) when
/// ITenantContext.TenantId is not already set - an unverified header set here first would silently
/// skip that verification. Callers that legitimately need tenant resolved before/without a JWT
/// (bot credentials, guest customer flows) already have their own DB-verified resolution: see
/// BotCredentialResolutionMiddleware and each service's EnsureTenantContextFrom... methods.
/// AuthorizeTenantAttribute independently re-derives and validates tenant from route/DB lookups for
/// staff/admin routes, so removing the route-value fallback here does not weaken that path.
/// </summary>
public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TenantResolutionMiddleware> _logger;

    public TenantResolutionMiddleware(RequestDelegate next, ILogger<TenantResolutionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext)
    {
        // If tenant context is already established (e.g. by a per-tenant bot credential earlier
        // in the pipeline), do not override it.
        if (tenantContext.TenantId.HasValue)
        {
            await _next(context);
            return;
        }

        if (context.User?.Identity?.IsAuthenticated == true)
        {
            var tenantClaims = context.User.FindAll("tenant_id").Select(c => c.Value).Distinct().ToList();
            if (tenantClaims.Count == 1 && System.Guid.TryParse(tenantClaims[0], out var userTenantId))
            {
                tenantContext.SetTenantId(userTenantId);
                _logger.LogInformation("TenantContext resolved from JWT claim: TenantId={TenantId} for Request={Path}", userTenantId, context.Request.Path);
            }
        }

        await _next(context);
    }
}
