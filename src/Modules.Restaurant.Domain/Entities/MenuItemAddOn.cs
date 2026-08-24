using RestaurantBotPOC.Platform.Core.Common;

namespace Modules.Restaurant.Domain.Entities;

/// <summary>
/// Join table mapping menu items to their customizable add-on choices.
/// </summary>
public class MenuItemAddOn : BaseEntity
{
    public MenuItemAddOn()
    {
        Id = Guid.Empty; // Overrides BaseEntity Guid.NewGuid() to let EF Core detect it as a new record
    }

    /// <summary>
    /// Gets or sets the menu item identifier.
    /// </summary>
    public Guid MenuItemId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the menu item.
    /// </summary>
    public MenuItem MenuItem { get; set; } = null!;

    /// <summary>
    /// Gets or sets the add-on identifier.
    /// </summary>
    public Guid AddOnId { get; set; }

    /// <summary>
    /// Gets or sets the navigation property for the add-on.
    /// </summary>
    public AddOn AddOn { get; set; } = null!;
}
