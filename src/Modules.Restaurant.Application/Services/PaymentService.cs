using Microsoft.Extensions.Logging;
using Modules.Restaurant.Application.Interfaces;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Enums;

namespace Modules.Restaurant.Application.Services;

/// <summary>
/// Service implementation that simulates payment transactions.
/// </summary>
public class PaymentService : IPaymentService
{
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(ILogger<PaymentService> _logger)
    {
        this._logger = _logger;
    }

    public Task<Payment> ProcessMockPaymentAsync(Guid orderId, PaymentMethod method, decimal amount)
    {
        _logger.LogInformation("Processing mock payment of {Amount} via {Method} for Order {OrderId}", 
            amount, method, orderId);

        var payment = new Payment
        {
            OrderId = orderId,
            TransactionId = $"TXN-{Guid.NewGuid().ToString().ToUpper()}",
            PaymentMethod = method,
            Amount = amount,
            PaymentStatus = PaymentStatus.Completed,
            PaymentDate = DateTime.UtcNow,
            CreatedDate = DateTime.UtcNow
        };

        _logger.LogInformation("Payment Mock Created: TransactionId={TransactionId}, Status=Completed", 
            payment.TransactionId);

        return Task.FromResult(payment);
    }
}
