using System;
using RestaurantBotPOC.Contracts.Common;

namespace Modules.Restaurant.Contracts.DTOs.Menu;

/// <summary>
/// Payload parameters required to update an existing add-on option.
/// </summary>
public class UpdateAddOnRequest : IHaveTenantId
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public bool IsAvailable { get; set; }
    public int DisplayOrder { get; set; }
}
