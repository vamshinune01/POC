using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Domain.Enums;

namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Service interface for processing customer payments.
/// </summary>
public interface IPaymentService
{
    /// <summary>
    /// Processes a mock checkout payment and records a transaction log.
    /// </summary>
    Task<Payment> ProcessMockPaymentAsync(Guid orderId, PaymentMethod method, decimal amount);
}
