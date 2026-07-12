namespace RestaurantBotPOC.Contracts.DTOs.Menu;

/// <summary>
/// Payload parameters required to update an existing menu category.
/// </summary>
public class UpdateMenuCategoryRequest
{
    public Guid Id { get; set; }
    public Guid RestaurantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
}
