using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Platform.Core.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace Modules.Restaurant.Api.Filters;

/// <summary>
/// Enforces multi-tenant authorization boundaries by validating the user's tenant memberships and contextual roles.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class AuthorizeTenantAttribute : Attribute, IAsyncActionFilter
{
    /// <summary>
    /// Gets or sets the comma-separated list of allowed merchant roles (e.g., RestaurantOwner, Manager, Staff).
    /// </summary>
    public string Roles { get; set; } = string.Empty;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var httpContext = context.HttpContext;
        var user = httpContext.User;

        // 1. Authenticated check
        if (user == null || user.Identity == null || !user.Identity.IsAuthenticated)
        {
            context.Result = new UnauthorizedObjectResult(new { success = false, message = "Authentication is required." });
            return;
        }

        bool isAdmin = user.IsInRole("Admin") || user.IsInRole("PlatformAdmin");

        // 3. Resolve TenantId - explicit target (route/DTO) takes priority over ambient context.
        // An action that names a specific target tenant/entity (route {tenantId}, an {id} that
        // resolves to an owned entity, or a DTO implementing IHaveTenantId) must be authorized
        // against THAT target, not against whatever tenant the caller's own JWT happens to
        // default to - those can differ, and the controller/service downstream acts on the
        // target, not on the caller's ambient tenant. Ambient context is only used as a fallback
        // for actions with no explicit target at all (e.g. a pure list/read-all action).
        Guid? tenantId = null;

        var tenantContext = httpContext.RequestServices.GetRequiredService<ITenantContext>();

        {
            if (context.RouteData.Values.TryGetValue("tenantId", out var routeVal) &&
                Guid.TryParse(routeVal?.ToString(), out var parsedRouteId))
            {
                tenantId = parsedRouteId;
            }
            else if (context.RouteData.Values.TryGetValue("id", out var idVal) && 
                     Guid.TryParse(idVal?.ToString(), out var id))
            {
                var controller = context.RouteData.Values["controller"]?.ToString();
                if (controller == "Tenant")
                {
                    tenantId = id;
                }
                else if (controller == "OrderManagement" || controller == "Order")
                {
                    var cache = httpContext.RequestServices.GetService<IMemoryCache>();
                    string cacheKey = $"order-tenant:{id}";
                    if (cache != null && cache.TryGetValue<Guid>(cacheKey, out var cachedId))
                    {
                        tenantId = cachedId;
                    }
                    else
                    {
                        var dbContext = httpContext.RequestServices.GetRequiredService<RestaurantBotPOCDbContext>();
                        var order = await dbContext.Orders
                            .IgnoreQueryFilters()
                            .FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted);
                        if (order != null)
                        {
                            tenantId = order.TenantId;
                            cache?.Set(cacheKey, tenantId.Value, TimeSpan.FromMinutes(5));
                        }
                    }
                }
                else if (controller == "MenuItem")
                {
                    var cache = httpContext.RequestServices.GetService<IMemoryCache>();
                    string cacheKey = $"menuitem-tenant:{id}";
                    if (cache != null && cache.TryGetValue<Guid>(cacheKey, out var cachedId))
                    {
                        tenantId = cachedId;
                    }
                    else
                    {
                        var dbContext = httpContext.RequestServices.GetRequiredService<RestaurantBotPOCDbContext>();
                        var item = await dbContext.MenuItems
                            .IgnoreQueryFilters()
                            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
                        if (item != null)
                        {
                            tenantId = item.TenantId;
                            cache?.Set(cacheKey, tenantId.Value, TimeSpan.FromMinutes(5));
                        }
                    }
                }
                else if (controller == "MenuCategory")
                {
                    var cache = httpContext.RequestServices.GetService<IMemoryCache>();
                    string cacheKey = $"menucat-tenant:{id}";
                    if (cache != null && cache.TryGetValue<Guid>(cacheKey, out var cachedId))
                    {
                        tenantId = cachedId;
                    }
                    else
                    {
                        var dbContext = httpContext.RequestServices.GetRequiredService<RestaurantBotPOCDbContext>();
                        var cat = await dbContext.MenuCategories
                            .IgnoreQueryFilters()
                            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
                        if (cat != null)
                        {
                            tenantId = cat.TenantId;
                            cache?.Set(cacheKey, tenantId.Value, TimeSpan.FromMinutes(5));
                        }
                    }
                }
                else if (controller == "AddOn")
                {
                    var cache = httpContext.RequestServices.GetService<IMemoryCache>();
                    string cacheKey = $"addon-tenant:{id}";
                    if (cache != null && cache.TryGetValue<Guid>(cacheKey, out var cachedId))
                    {
                        tenantId = cachedId;
                    }
                    else
                    {
                        var dbContext = httpContext.RequestServices.GetRequiredService<RestaurantBotPOCDbContext>();
                        var addOn = await dbContext.AddOns
                            .IgnoreQueryFilters()
                            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
                        if (addOn != null)
                        {
                            tenantId = addOn.TenantId;
                            cache?.Set(cacheKey, tenantId.Value, TimeSpan.FromMinutes(5));
                        }
                    }
                }
            }
            else if (context.RouteData.Values.TryGetValue("issueId", out var issueIdVal) && 
                     Guid.TryParse(issueIdVal?.ToString(), out var issueId))
            {
                var cache = httpContext.RequestServices.GetService<IMemoryCache>();
                string cacheKey = $"issue-tenant:{issueId}";
                if (cache != null && cache.TryGetValue<Guid>(cacheKey, out var cachedId))
                {
                    tenantId = cachedId;
                }
                else
                {
                    var dbContext = httpContext.RequestServices.GetRequiredService<RestaurantBotPOCDbContext>();
                    var issue = await dbContext.CustomerIssues
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(i => i.Id == issueId && !i.IsDeleted);
                    if (issue != null)
                    {
                        tenantId = issue.TenantId;
                        cache?.Set(cacheKey, tenantId.Value, TimeSpan.FromMinutes(5));
                    }
                }
            }
        }

        // Try resolving from action arguments using type-safe IHaveTenantId interface
        if (!tenantId.HasValue)
        {
            foreach (var arg in context.ActionArguments.Values)
            {
                if (arg is RestaurantBotPOC.Contracts.Common.IHaveTenantId hasTenantId)
                {
                    tenantId = hasTenantId.TenantId;
                    break;
                }
            }
        }

        // A "tenantId" action argument bound from the query string (e.g. the menu/add-on list
        // actions, GET /api/menucategories?tenantId=...) names a target just as explicitly as a
        // route {tenantId} or an IHaveTenantId DTO does, so treat it the same way. This is a
        // candidate target only, not a grant: for a non-admin caller it still has to survive the
        // active-tenant, tenant_id-claim and membership checks below, so passing someone else's
        // tenant here yields 403 rather than access. Without this, those actions resolved no
        // target at all, fell back to ambient context, and returned a silent empty list to any
        // caller with no ambient tenant (notably platform Admin) even though they were authorized.
        if (!tenantId.HasValue &&
            context.ActionArguments.TryGetValue("tenantId", out var argTenantId) &&
            argTenantId is Guid argTenantGuid &&
            argTenantGuid != Guid.Empty)
        {
            tenantId = argTenantGuid;
        }

        // Fallback: no explicit target found in the request (route/id-lookup/IHaveTenantId all
        // came up empty) - use the caller's own ambient tenant context, e.g. for a pure list/
        // read-all action with nothing else to target.
        if (!tenantId.HasValue && tenantContext.TenantId.HasValue)
        {
            tenantId = tenantContext.TenantId;
        }

        // Global PlatformAdmin/Admin bypass. Still needs the ambient tenant context set - from
        // the target resolved above via route/DB lookup, never from an unvalidated ambient claim -
        // because downstream repository queries fail closed on ITenantContext.TenantId regardless
        // of who's asking. Admin skips the active-tenant/claims/membership checks below since
        // those model a restaurant-owner's relationship to one tenant, not a platform account's.
        if (isAdmin)
        {
            if (tenantId.HasValue)
            {
                tenantContext.SetTenantId(tenantId.Value);
            }
            await next();
            return;
        }

        if (!tenantId.HasValue)
        {
            context.Result = new BadRequestObjectResult(new { success = false, message = "Tenant context is missing or invalid." });
            return;
        }

        // Establish tenant context for the rest of this request. A user belonging to multiple
        // tenants (frozen architecture 2.1) has no context set by TenantResolutionMiddleware -
        // this is the first point their resolved tenant becomes authoritative, and every
        // repository query for the remainder of the request (including this filter's own checks
        // below) depends on it now that the tenant query filter fails closed.
        tenantContext.SetTenantId(tenantId.Value);

        var unitOfWork = httpContext.RequestServices.GetRequiredService<IPlatformUnitOfWork>();

        // 4. Validate the tenant itself is active - a valid JWT must not grant continued access
        // to a suspended/deactivated tenant.
        var tenantRecord = await unitOfWork.Tenants.GetByIdAsync(tenantId.Value);
        if (tenantRecord == null || tenantRecord.IsDeleted || tenantRecord.Status != "Active")
        {
            context.Result = new ObjectResult(new { success = false, message = "Access denied. This restaurant's account is not active." }) { StatusCode = 403 };
            return;
        }

        // 5. Validate user is assigned to this tenant via claims
        var tenantClaims = user.FindAll("tenant_id").Select(c => c.Value).ToList();
        if (!tenantClaims.Contains(tenantId.Value.ToString()))
        {
            context.Result = new ObjectResult(new { success = false, message = "Access denied. You do not belong to this restaurant location." }) { StatusCode = 403 };
            return;
        }

        // 6. Validate dynamic membership status and roles inside the database
        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            context.Result = new UnauthorizedObjectResult(new { success = false, message = "Invalid user credentials." });
            return;
        }

        var memberships = await unitOfWork.TenantMemberships.FindAsync(m => 
            m.UserId == userId && 
            m.TenantId == tenantId.Value && 
            m.Status == "Active" && 
            !m.IsDeleted);

        var membership = memberships.FirstOrDefault();
        if (membership == null)
        {
            context.Result = new ObjectResult(new { success = false, message = "Access denied. Active membership not found for this restaurant." }) { StatusCode = 403 };
            return;
        }

        // 7. Check context role match if roles specified
        if (!string.IsNullOrWhiteSpace(Roles))
        {
            var allowedRoles = Roles.Split(',').Select(r => r.Trim());
            if (!allowedRoles.Contains(membership.Role, StringComparer.OrdinalIgnoreCase))
            {
                context.Result = new ObjectResult(new { success = false, message = $"Access denied. Context role '{membership.Role}' does not satisfy permissions." }) { StatusCode = 403 };
                return;
            }
        }

        await next();
    }
}
