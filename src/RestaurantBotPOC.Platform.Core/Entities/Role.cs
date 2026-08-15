using RestaurantBotPOC.Platform.Core.Common;

namespace RestaurantBotPOC.Platform.Core.Entities;

/// <summary>
/// Represents a security role assigned to users for authorization.
/// </summary>
public class Role : AuditableEntity
{
    /// <summary>
    /// Gets or sets the unique name of the role.
    /// </summary>
    public string Name { get; set; } = string.Empty;


}
