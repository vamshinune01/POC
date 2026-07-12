using RestaurantBotPOC.Domain.Entities;

namespace RestaurantBotPOC.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to Payment entities.
/// </summary>
public interface IPaymentRepository : IGenericRepository<Payment>
{
}
