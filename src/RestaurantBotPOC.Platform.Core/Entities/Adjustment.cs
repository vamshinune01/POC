using RestaurantBotPOC.Platform.Core.Common;

namespace RestaurantBotPOC.Platform.Core.Entities;

/// <summary>
/// A manual credit or charge correction against an <see cref="Invoice"/>. Entity only for now -
/// no service applies these yet.
/// </summary>
public class Adjustment : AuditableEntity
{
    public Guid TenantId { get; set; }

    public Guid InvoiceId { get; set; }

    public decimal Amount { get; set; }

    public string Reason { get; set; } = string.Empty;
}
