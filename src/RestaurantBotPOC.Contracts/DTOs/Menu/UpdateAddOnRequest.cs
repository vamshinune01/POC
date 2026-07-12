namespace RestaurantBotPOC.Contracts.DTOs.Menu;

/// <summary>
/// Payload parameters required to update an existing add-on option.
/// </summary>
public class UpdateAddOnRequest
{
    public Guid Id { get; set; }
    public Guid RestaurantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public bool IsAvailable { get; set; }
    public int DisplayOrder { get; set; }
}
