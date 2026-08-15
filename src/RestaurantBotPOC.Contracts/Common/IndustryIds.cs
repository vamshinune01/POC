namespace RestaurantBotPOC.Contracts.Common;

/// <summary>
/// Controlled registry of industry identifiers a Tenant can declare via <c>Tenant.IndustryId</c>.
/// A string registry, not an enum, so a new industry module doesn't require redeploying every
/// project that references this type.
/// </summary>
public static class IndustryIds
{
    public const string Restaurant = "restaurant";
}
