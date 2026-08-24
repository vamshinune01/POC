using Modules.Restaurant.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to Payment entities.
/// </summary>
public interface IPaymentRepository : IGenericRepository<Payment>
{
}
