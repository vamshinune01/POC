namespace RestaurantBotPOC.Contracts.DTOs.Menu;

/// <summary>
/// Data Transfer Object representing a menu category.
/// </summary>
public class MenuCategoryDto
{
    public Guid Id { get; set; }
    public Guid RestaurantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
}
