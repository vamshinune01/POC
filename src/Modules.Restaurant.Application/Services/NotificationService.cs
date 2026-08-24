using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Modules.Restaurant.Application.Interfaces;

namespace Modules.Restaurant.Application.Services;

/// <summary>
/// Mock implementation of the notification service for logging events.
/// </summary>
public class NotificationService : INotificationService
{
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(ILogger<NotificationService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task NotifyOrderCreatedAsync(Guid orderId, string orderNumber, decimal totalAmount)
    {
        _logger.LogInformation("NOTIFICATION DIALER: New Order Checked Out! OrderId={OrderId}, OrderNumber={OrderNumber}, TotalAmount={TotalAmount}",
            orderId, orderNumber, totalAmount);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task NotifyIssueReportedAsync(Guid issueId, string orderNumber, string description)
    {
        _logger.LogWarning("NOTIFICATION DIALER: Support Issue Reported! IssueId={IssueId}, OrderNumber={OrderNumber}, Description={Description}",
            issueId, orderNumber, description);
        return Task.CompletedTask;
    }
}
