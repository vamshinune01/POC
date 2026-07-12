namespace RestaurantBotPOC.Contracts.DTOs.Menu;

/// <summary>
/// Payload parameters required to create a new add-on option.
/// </summary>
public class CreateAddOnRequest
{
    public Guid RestaurantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public bool IsAvailable { get; set; } = true;
    public int DisplayOrder { get; set; }
}
