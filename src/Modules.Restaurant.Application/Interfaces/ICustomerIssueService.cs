using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Order;

namespace Modules.Restaurant.Application.Interfaces;

/// <summary>
/// Service interface for managing customer support issues and complaints.
/// </summary>
public interface ICustomerIssueService
{
    /// <summary>
    /// Submits a new issue/complaint for an order after validating the customer's phone number matches.
    /// </summary>
    Task<BaseResponse> ReportIssueAsync(Guid orderId, string phoneNumber, string description);

    /// <summary>
    /// Retrieves all reported customer issues for a specific restaurant location (tenant).
    /// </summary>
    Task<ApiResponse<IReadOnlyList<CustomerIssueDto>>> GetIssuesForTenantAsync(Guid tenantId);

    /// <summary>
    /// Marks a reported customer issue as resolved.
    /// </summary>
    Task<BaseResponse> ResolveIssueAsync(Guid issueId, Guid tenantId);
}
