using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Entities;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Represents a category for grouping menu items (e.g., Appetizers, Beverages, Biryani).
/// </summary>
public class MenuCategory : AuditableEntity
{
    /// <summary>
    /// Gets or sets the associated tenant identifier.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the tenant this category belongs to.
    /// </summary>
    public Tenant Tenant { get; set; } = null!;

    /// <summary>
    /// Gets or sets the name of the menu category.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a description of the category.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the display order of the category.
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the category is active.
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// Gets or sets the collection of menu items within this category.
    /// </summary>
    public ICollection<MenuItem> MenuItems { get; set; } = new List<MenuItem>();
}
