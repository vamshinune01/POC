using RestaurantBotPOC.Domain.Common;

namespace RestaurantBotPOC.Domain.Entities;

/// <summary>
/// Represents a security role assigned to users for authorization.
/// </summary>
public class Role : AuditableEntity
{
    /// <summary>
    /// Gets or sets the unique name of the role.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the collection of users assigned to this role.
    /// </summary>
    public ICollection<User> Users { get; set; } = new List<User>();
}
