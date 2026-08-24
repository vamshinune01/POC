using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Order;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Application.Services;

/// <summary>
/// Service managing guest customer support issue ticketing workflow.
/// </summary>
public class CustomerIssueService : ICustomerIssueService
{
    private readonly IRestaurantUnitOfWork _unitOfWork;
    private readonly INotificationService _notificationService;
    private readonly ILogger<CustomerIssueService> _logger;
    private readonly ITenantContext _tenantContext;

    public CustomerIssueService(
        IRestaurantUnitOfWork unitOfWork,
        INotificationService notificationService,
        ILogger<CustomerIssueService> logger,
        ITenantContext tenantContext)
    {
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
        _logger = logger;
        _tenantContext = tenantContext;
    }

    /// <inheritdoc />
    public async Task<BaseResponse> ReportIssueAsync(Guid orderId, string phoneNumber, string description)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber) || string.IsNullOrWhiteSpace(description))
        {
            return new BaseResponse
            {
                Success = false,
                Message = "Phone number and issue description are required."
            };
        }

        // Anonymous customer-facing endpoint: tenant isn't known yet. Resolve it from the order
        // itself, bypassing the tenant filter deliberately for this one lookup.
        if (!_tenantContext.TenantId.HasValue)
        {
            var matches = await _unitOfWork.Orders.FindIgnoringTenantScopeAsync(o => o.Id == orderId && !o.IsDeleted);
            var match = matches.FirstOrDefault();
            if (match == null)
            {
                return new BaseResponse { Success = false, Message = "Order not found." };
            }

            _tenantContext.SetTenantId(match.TenantId);
        }

        // 1. Fetch order with customer details to verify ownership
        var order = await _unitOfWork.Orders.GetWithDetailsAsync(orderId);
        if (order == null || order.IsDeleted)
        {
            return new BaseResponse
            {
                Success = false,
                Message = "Order not found."
            };
        }

        if (order.RestaurantCustomer == null || order.RestaurantCustomer.PhoneNumber != phoneNumber)
        {
            _logger.LogWarning("Access Denied: Phone number {ProvidedPhone} does not match Order {OrderId} customer phone {CustomerPhone}",
                phoneNumber, orderId, order.RestaurantCustomer?.PhoneNumber);
            return new BaseResponse
            {
                Success = false,
                Message = "You are not authorized to report an issue for this order."
            };
        }

        // 2. Create the CustomerIssue entity
        var issue = new CustomerIssue
        {
            Id = Guid.NewGuid(),
            OrderId = order.Id,
            TenantId = order.TenantId,
            IssueType = "General",
            Description = description,
            Status = "Open",
            CreatedDate = DateTime.UtcNow,
            CreatedBy = "CustomerSystem"
        };

        await _unitOfWork.CustomerIssues.AddAsync(issue);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Customer issue reported: IssueId={IssueId} for Order={OrderNumber} at Tenant={TenantId}",
            issue.Id, order.OrderNumber, order.TenantId);

        // 3. Dispatch mock notification to the merchant
        await _notificationService.NotifyIssueReportedAsync(issue.Id, order.OrderNumber, description);

        return new BaseResponse
        {
            Success = true,
            Message = "Issue reported successfully. Support has been notified."
        };
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<CustomerIssueDto>>> GetIssuesForTenantAsync(Guid tenantId)
    {
        // 1. Fetch all non-deleted issues for the tenant, eagerly loading Order and Customer
        var (issues, _) = await _unitOfWork.CustomerIssues.GetPagedAsync(
            pageNumber: 1,
            pageSize: 500,
            predicate: i => i.TenantId == tenantId && !i.IsDeleted,
            orderBy: q => q.OrderByDescending(i => i.CreatedDate),
            includeProperties: "Order,Order.RestaurantCustomer");

        // 2. Map to DTOs
        var dtos = issues.Select(i => new CustomerIssueDto
        {
            Id = i.Id,
            OrderId = i.OrderId,
            OrderNumber = i.Order?.OrderNumber ?? "Unknown",
            CustomerName = i.Order?.RestaurantCustomer != null 
                ? $"{i.Order.RestaurantCustomer.FirstName} {i.Order.RestaurantCustomer.LastName}".Trim() 
                : "Guest Customer",
            CustomerPhone = i.Order?.RestaurantCustomer?.PhoneNumber ?? "Unknown",
            Description = i.Description,
            IsResolved = i.Status.Equals("Resolved", StringComparison.OrdinalIgnoreCase),
            CreatedDate = i.CreatedDate,
            ResolvedDate = i.ResolvedAt
        }).ToList();

        return ApiResponse<IReadOnlyList<CustomerIssueDto>>.SuccessResponse(dtos, "Customer issues loaded successfully.");
    }

    /// <inheritdoc />
    public async Task<BaseResponse> ResolveIssueAsync(Guid issueId, Guid tenantId)
    {
        var issue = await _unitOfWork.CustomerIssues.GetByIdAsync(issueId);
        if (issue == null || issue.IsDeleted)
        {
            return new BaseResponse
            {
                Success = false,
                Message = "Customer issue ticket not found."
            };
        }

        if (issue.TenantId != tenantId)
        {
            _logger.LogWarning("Resolve Issue Blocked — Issue {IssueId} does not belong to Tenant {TenantId}", issueId, tenantId);
            return new BaseResponse
            {
                Success = false,
                Message = "Access denied. Ticket does not belong to your restaurant."
            };
        }

        issue.Status = "Resolved";
        issue.ResolvedAt = DateTime.UtcNow;
        issue.ResolutionNotes = "Issue marked resolved by merchant dashboard.";
        issue.ModifiedDate = DateTime.UtcNow;
        issue.ModifiedBy = "MerchantDashboard";

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Customer issue resolved: IssueId={IssueId} for Tenant={TenantId}", issueId, tenantId);

        return new BaseResponse
        {
            Success = true,
            Message = "Issue ticket marked resolved successfully."
        };
    }
}
