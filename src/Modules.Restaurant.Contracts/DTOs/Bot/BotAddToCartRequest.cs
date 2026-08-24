namespace Modules.Restaurant.Contracts.DTOs.Bot;

/// <summary>
/// Natural language custom parameters to add item to customer shopping cart.
/// </summary>
public class BotAddToCartRequest
{
    public Guid RestaurantCustomerId { get; set; }
    public Guid MenuItemId { get; set; }
    public int Quantity { get; set; } = 1;
    public string? SpiceLevelName { get; set; }
    public List<string> AddOnNames { get; set; } = new();
}
