using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Enums;

namespace Modules.Restaurant.Application.Interfaces;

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
