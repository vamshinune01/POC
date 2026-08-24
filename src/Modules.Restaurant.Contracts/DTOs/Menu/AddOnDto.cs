namespace Modules.Restaurant.Contracts.DTOs.Menu;

/// <summary>
/// Data Transfer Object representing a menu add-on option.
/// </summary>
public class AddOnDto
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public bool IsAvailable { get; set; }
    public int DisplayOrder { get; set; }
}
