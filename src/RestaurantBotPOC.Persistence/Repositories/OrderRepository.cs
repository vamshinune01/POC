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
            .Include(o => o.Payment)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.OrderItemAddOns)
            .FirstOrDefaultAsync(o => o.Id == id && !o.IsDeleted);
    }

    public async Task<IReadOnlyList<Order>> GetPendingOrdersAsync(Guid restaurantId)
    {
        return await DbSet
            .Include(o => o.Payment)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.OrderItemAddOns)
            .Where(o => o.RestaurantId == restaurantId && o.OrderStatus == OrderStatus.New && !o.IsDeleted)
            .OrderBy(o => o.CreatedDate)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<Order>> GetCustomerOrdersAsync(Guid customerId)
    {
        return await DbSet
            .Include(o => o.Payment)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.OrderItemAddOns)
            .Where(o => o.CustomerId == customerId && !o.IsDeleted)
            .OrderByDescending(o => o.CreatedDate)
            .ToListAsync();
    }
}
