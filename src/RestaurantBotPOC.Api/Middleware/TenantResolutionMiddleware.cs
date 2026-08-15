using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Platform.Core.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Api.Middleware;

/// <summary>
/// Intercepts requests, resolves the active TenantId, and registers it to ITenantContext.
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
        // in the pipeline), do not let a client-suppliable header/route/query value override it.
        if (tenantContext.TenantId.HasValue)
        {
            await _next(context);
            return;
        }

        Guid? tenantId = null;

        // 1. Resolve from custom header
        if (context.Request.Headers.TryGetValue("X-Tenant-Id", out var headerVal) && 
            Guid.TryParse(headerVal.ToString(), out var parsedHeaderId))
        {
            tenantId = parsedHeaderId;
        }

        // 2. Resolve from query string
        if (tenantId == null && 
            context.Request.Query.TryGetValue("tenantId", out var queryVal) && 
            Guid.TryParse(queryVal.ToString(), out var parsedQueryId))
        {
            tenantId = parsedQueryId;
        }

        // 3. Resolve from route values (no database queries)
        if (tenantId == null)
        {
            var routeData = context.GetRouteData();
            if (routeData != null)
            {
                // A. Direct route parameter: {tenantId}
                if (routeData.Values.TryGetValue("tenantId", out var routeVal) && 
                    Guid.TryParse(routeVal?.ToString(), out var parsedRouteId))
                {
                    tenantId = parsedRouteId;
                }
                // B. Generic ID parameter: {id} only if route target is the Tenant controller
                else if (routeData.Values.TryGetValue("id", out var idVal) && 
                         Guid.TryParse(idVal?.ToString(), out var id))
                {
                    var controller = routeData.Values["controller"]?.ToString();
                    if (controller == "Tenant")
                    {
                        tenantId = id;
                    }
                }
            }
        }

        // 4. Resolve from JWT Claims (default if user belongs to exactly one tenant location)
        if (tenantId == null && context.User?.Identity?.IsAuthenticated == true)
        {
            var tenantClaims = context.User.FindAll("tenant_id").Select(c => c.Value).Distinct().ToList();
            if (tenantClaims.Count == 1 && Guid.TryParse(tenantClaims[0], out var userTenantId))
            {
                tenantId = userTenantId;
            }
        }

        if (tenantId.HasValue)
        {
            tenantContext.SetTenantId(tenantId.Value);
            _logger.LogInformation("TenantContext resolved and set: TenantId={TenantId} for Request={Path}", tenantId.Value, context.Request.Path);
        }
        else
        {
            _logger.LogDebug("No tenant resolved for Request={Path}. Running in global/platform context.", context.Request.Path);
        }

        await _next(context);
    }
}
