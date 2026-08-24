using Microsoft.EntityFrameworkCore;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Enums;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Implements database queries for Order entities.
/// </summary>
public class OrderRepository : GenericRepository<Order>, IOrderRepository
{
    public OrderRepository(RestaurantBotPOCDbContext context) : base(context)
    {
    }

    public async Task<Order?> GetWithDetailsAsync(Guid id)
    {
        return await DbSet
            .Include(o => o.RestaurantCustomer)
            .Include(o => o.Payment)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.OrderItemAddOns)
            .FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted);
    }

    public async Task<IReadOnlyList<Order>> GetPendingOrdersAsync(Guid tenantId)
    {
        return await DbSet
            .Include(o => o.Payment)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.OrderItemAddOns)
            .Where(o => o.TenantId == tenantId && o.OrderStatus == OrderStatus.New && !o.IsDeleted)
            .OrderBy(o => o.CreatedDate)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Order>> GetCustomerOrdersAsync(Guid restaurantCustomerId)
    {
        return await DbSet
            .Include(o => o.Payment)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.OrderItemAddOns)
            .Where(o => o.RestaurantCustomerId == restaurantCustomerId && !o.IsDeleted)
            .OrderByDescending(o => o.CreatedDate)
            .ToListAsync();
    }

    public async Task<(IReadOnlyList<Order> Orders, int TotalCount)> GetByRestaurantWithFilterAsync(
        Guid tenantId, OrderStatus? statusFilter, int pageNumber, int pageSize)
    {
        var cancellationWindow = await Context.RestaurantTenantSettings
            .Where(s => s.TenantId == tenantId)
            .Select(s => s.CancellationWindowMinutes)
            .FirstOrDefaultAsync();

        if (cancellationWindow <= 0) cancellationWindow = 2;

        var gracePeriodThreshold = DateTime.UtcNow.AddMinutes(-cancellationWindow);

        var query = DbSet
            .Include(o => o.RestaurantCustomer)
            .Include(o => o.OrderItems)
            .Where(o => o.TenantId == tenantId && !o.IsDeleted)
            .Where(o => !(o.OrderStatus == OrderStatus.New && 
                          o.PickupTime == null && 
                          o.CreatedDate > gracePeriodThreshold));

        if (statusFilter.HasValue)
        {
            query = query.Where(o => o.OrderStatus == statusFilter.Value);
        }

        var totalCount = await query.CountAsync();

        var orders = await query
            .OrderByDescending(o => o.CreatedDate)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (orders, totalCount);
    }

    public async Task<IReadOnlyList<Order>> GetSalesReportAsync(
        Guid tenantId, DateTime fromDate, DateTime toDate)
    {
        var cancellationWindow = await Context.RestaurantTenantSettings
            .Where(s => s.TenantId == tenantId)
            .Select(s => s.CancellationWindowMinutes)
            .FirstOrDefaultAsync();

        if (cancellationWindow <= 0) cancellationWindow = 2;

        var gracePeriodThreshold = DateTime.UtcNow.AddMinutes(-cancellationWindow);

        return await DbSet
            .Where(o => o.TenantId == tenantId
                     && !o.IsDeleted
                     && o.CreatedDate >= fromDate
                     && o.CreatedDate < toDate)
            .Where(o => !(o.OrderStatus == OrderStatus.New && 
                          o.PickupTime == null && 
                          o.CreatedDate > gracePeriodThreshold))
            .OrderBy(o => o.CreatedDate)
            .ToListAsync();
    }
}

