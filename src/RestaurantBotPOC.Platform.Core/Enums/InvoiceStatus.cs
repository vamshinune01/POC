namespace RestaurantBotPOC.Platform.Core.Enums;

/// <summary>
/// Defines the lifecycle states of an invoice.
/// </summary>
public enum InvoiceStatus
{
    Draft,
    Issued,
    Paid,
    Void
}
