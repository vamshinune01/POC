namespace RestaurantBotPOC.Platform.Core.Common;

/// <summary>
/// Base class for all domain entities, defining a unique identifier.
/// </summary>
public abstract class BaseEntity
{
    /// <summary>
    /// Gets or sets the unique identifier for the entity.
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();
}
