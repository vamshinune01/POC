namespace Modules.Restaurant.Contracts.DTOs.Cart;

/// <summary>
/// Request payload to update an existing cart item's customization and quantity.
/// </summary>
public class UpdateCartItemRequest
{
    /// <summary>
    /// Gets or sets the updated quantity.
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// Gets or sets the updated spice level identifier. Optional.
    /// </summary>
    public Guid? SpiceLevelId { get; set; }

    /// <summary>
    /// Gets or sets the updated list of selected add-on identifiers. Optional.
    /// </summary>
    public List<Guid> AddOnIds { get; set; } = new();

    /// <summary>
    /// Gets or sets the updated special instructions. Optional.
    /// </summary>
    public string? SpecialInstructions { get; set; }
}
