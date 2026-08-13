using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Domain.Interfaces;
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

        // 3. Resolve from route values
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
                // B. Indirect route parameter: {restaurantCustomerId}
                else if (routeData.Values.TryGetValue("restaurantCustomerId", out var customerIdVal) && 
                         Guid.TryParse(customerIdVal?.ToString(), out var customerId))
                {
                    var dbContext = context.RequestServices.GetRequiredService<RestaurantBotPOCDbContext>();
                    var customer = await dbContext.Customers
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(c => c.Id == customerId && !c.IsDeleted);
                    if (customer != null)
                    {
                        tenantId = customer.TenantId;
                    }
                }
                // C. Indirect route parameter: {cartItemId}
                else if (routeData.Values.TryGetValue("cartItemId", out var cartItemIdVal) && 
                         Guid.TryParse(cartItemIdVal?.ToString(), out var cartItemId))
                {
                    var dbContext = context.RequestServices.GetRequiredService<RestaurantBotPOCDbContext>();
                    var cartItem = await dbContext.CartItems
                        .IgnoreQueryFilters()
                        .Include(ci => ci.Cart)
                        .FirstOrDefaultAsync(ci => ci.Id == cartItemId && !ci.IsDeleted);
                    if (cartItem?.Cart != null)
                    {
                        tenantId = cartItem.Cart.TenantId;
                    }
                }
                // D. Indirect route parameter: {orderId}
                else if (routeData.Values.TryGetValue("orderId", out var orderIdVal) && 
                         Guid.TryParse(orderIdVal?.ToString(), out var orderId))
                {
                    var dbContext = context.RequestServices.GetRequiredService<RestaurantBotPOCDbContext>();
                    var order = await dbContext.Orders
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(o => o.Id == orderId && !o.IsDeleted);
                    if (order != null)
                    {
                        tenantId = order.TenantId;
                    }
                }
                // E. Indirect route parameter: {orderNumber}
                else if (routeData.Values.TryGetValue("orderNumber", out var orderNumberVal) && 
                         orderNumberVal != null)
                {
                    var dbContext = context.RequestServices.GetRequiredService<RestaurantBotPOCDbContext>();
                    var order = await dbContext.Orders
                        .IgnoreQueryFilters()
                        .FirstOrDefaultAsync(o => o.OrderNumber == orderNumberVal.ToString() && !o.IsDeleted);
                    if (order != null)
                    {
                        tenantId = order.TenantId;
                    }
                }
                // F. Generic ID parameter: {id} mapped dynamically by controller type
                else if (routeData.Values.TryGetValue("id", out var idVal) && 
                         Guid.TryParse(idVal?.ToString(), out var id))
                {
                    var controller = routeData.Values["controller"]?.ToString();
                    var dbContext = context.RequestServices.GetRequiredService<RestaurantBotPOCDbContext>();

                    if (controller == "MenuItem")
                    {
                        var item = await dbContext.MenuItems.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
                        if (item != null) tenantId = item.TenantId;
                    }
                    else if (controller == "MenuCategory")
                    {
                        var cat = await dbContext.MenuCategories.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
                        if (cat != null) tenantId = cat.TenantId;
                    }
                    else if (controller == "AddOn")
                    {
                        var addOn = await dbContext.AddOns.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);
                        if (addOn != null) tenantId = addOn.TenantId;
                    }
                    else if (controller == "Tenant")
                    {
                        tenantId = id;
                    }
                }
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
