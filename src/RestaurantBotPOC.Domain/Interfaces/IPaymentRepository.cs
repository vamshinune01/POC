using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to Payment entities.
/// </summary>
public interface IPaymentRepository : IGenericRepository<Payment>
{
}
