namespace Modules.Restaurant.Contracts.DTOs.Bot;

/// <summary>
/// Simplified cart response containing flat details and customization info.
/// </summary>
public class BotCartResponse
{
    public List<BotCartItemDto> Items { get; set; } = new();
    public decimal Total { get; set; }
}

/// <summary>
/// Simplified item details inside cart.
/// </summary>
public class BotCartItemDto
{
    public Guid CartItemId { get; set; } // included for easy removal
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Customization { get; set; } = string.Empty;
    public decimal Price { get; set; }
}
