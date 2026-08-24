namespace Modules.Restaurant.Contracts.DTOs.Bot;

/// <summary>
/// Simplified menu item detail returned for AI query matching.
/// </summary>
public class MenuSearchResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string CategoryName { get; set; } = string.Empty;
}
