using System;

namespace Modules.Restaurant.Contracts.DTOs.Order;

/// <summary>
/// Data transfer object representing a reported customer support issue.
/// </summary>
public class CustomerIssueDto
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsResolved { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? ResolvedDate { get; set; }
}
