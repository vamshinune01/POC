using System;
using RestaurantBotPOC.Contracts.Common;

namespace Modules.Restaurant.Contracts.DTOs.Menu;

/// <summary>
/// Payload parameters required to create a new menu item.
/// </summary>
public class CreateMenuItemRequest : IHaveTenantId
{
    public Guid TenantId { get; set; }
    public Guid CategoryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ShortDescription { get; set; }
    public decimal Price { get; set; }
    public int PreparationTimeMinutes { get; set; }
    public string? ImageUrl { get; set; }
    public int? Calories { get; set; }
    public bool IsVegetarian { get; set; }
    public bool IsVegan { get; set; }
    public bool IsGlutenFree { get; set; }
    public bool IsAvailable { get; set; } = true;
    public int DisplayOrder { get; set; }

    /// <summary>
    /// Gets or sets the list of associated spice level IDs.
    /// </summary>
    public List<Guid> SpiceLevelIds { get; set; } = new();

    /// <summary>
    /// Gets or sets the list of associated add-on IDs.
    /// </summary>
    public List<Guid> AddOnIds { get; set; } = new();
}
