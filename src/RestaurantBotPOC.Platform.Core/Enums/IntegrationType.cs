namespace RestaurantBotPOC.Platform.Core.Enums;

/// <summary>
/// The four integration categories (Detailed Architecture Sec 12): a new category is an
/// architecture change (new adapter interfaces), not a data-only addition, so this is an enum
/// rather than a string registry like IndustryIds/MetricTypes.
/// </summary>
public enum IntegrationType
{
    Payment,
    Notification,
    ExternalBusinessSystem,
    AIProvider
}
