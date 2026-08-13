using Microsoft.EntityFrameworkCore;
using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Domain.Enums;
using RestaurantBotPOC.Domain.Interfaces;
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
        var query = DbSet
            .Include(o => o.RestaurantCustomer)
            .Include(o => o.OrderItems)
            .Where(o => o.TenantId == tenantId && !o.IsDeleted);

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
        return await DbSet
            .Where(o => o.TenantId == tenantId
                     && !o.IsDeleted
                     && o.CreatedDate >= fromDate
                     && o.CreatedDate < toDate)
            .OrderBy(o => o.CreatedDate)
            .ToListAsync();
    }
}

