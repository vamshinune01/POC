using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Platform;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Application.Services;

/// <summary>
/// Implements the restaurant module's notification events by delegating to the platform's
/// pluggable IPlatformNotificationService (falls back to the "Mock" provider - logs instead of
/// sending - until the tenant configures a real one). Tenant context is read from ITenantContext
/// rather than added as a parameter here, since both call sites (checkout, issue reporting)
/// already establish it before calling in - see OrderService.CheckoutAsync and
/// CustomerIssueService.ReportIssueAsync.
/// </summary>
public class NotificationService : INotificationService
{
    private readonly IPlatformNotificationService _platformNotificationService;
    private readonly ITenantContext _tenantContext;

    public NotificationService(IPlatformNotificationService platformNotificationService, ITenantContext tenantContext)
    {
        _platformNotificationService = platformNotificationService;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public Task NotifyOrderCreatedAsync(Guid orderId, string orderNumber, decimal totalAmount)
    {
        return _platformNotificationService.NotifyAsync(RequireTenantId(), "OrderCreated", new Dictionary<string, string>
        {
            ["orderId"] = orderId.ToString(),
            ["orderNumber"] = orderNumber,
            ["totalAmount"] = totalAmount.ToString("F2")
        });
    }

    /// <inheritdoc />
    public Task NotifyIssueReportedAsync(Guid issueId, string orderNumber, string description)
    {
        return _platformNotificationService.NotifyAsync(RequireTenantId(), "IssueReported", new Dictionary<string, string>
        {
            ["issueId"] = issueId.ToString(),
            ["orderNumber"] = orderNumber,
            ["description"] = description
        });
    }

    private Guid RequireTenantId()
    {
        return _tenantContext.TenantId
            ?? throw new InvalidOperationException("NotificationService called without an established tenant context.");
    }
}
