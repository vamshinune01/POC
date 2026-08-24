using System;

namespace Modules.Restaurant.Contracts.DTOs.Order;

/// <summary>
/// Payload to report a new customer support issue.
/// </summary>
public class ReportIssueRequest
{
    public Guid OrderId { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
