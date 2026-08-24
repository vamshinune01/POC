using System;
using RestaurantBotPOC.Contracts.Common;

namespace Modules.Restaurant.Contracts.DTOs.Menu;

/// <summary>
/// Payload parameters required to create a new add-on option.
/// </summary>
public class CreateAddOnRequest : IHaveTenantId
{
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public bool IsAvailable { get; set; } = true;
    public int DisplayOrder { get; set; }
}
