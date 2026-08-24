using System;
using System.Threading.Tasks;

namespace Modules.Restaurant.Application.Interfaces;

/// <summary>
/// Service interface for simulating real-time merchant notifications on new orders or support issues.
/// </summary>
public interface INotificationService
{
    /// <summary>
    /// Dispatches a notification when a new order is successfully checked out.
    /// </summary>
    Task NotifyOrderCreatedAsync(Guid orderId, string orderNumber, decimal totalAmount);

    /// <summary>
    /// Dispatches a notification when a new customer issue is reported.
    /// </summary>
    Task NotifyIssueReportedAsync(Guid issueId, string orderNumber, string description);
}
