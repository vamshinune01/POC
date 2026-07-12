namespace RestaurantBotPOC.Contracts.DTOs.Auth;

/// <summary>
/// Data Transfer Object representing a user role.
/// </summary>
public class RoleDto
{
    /// <summary>
    /// Gets or sets the unique identifier of the role.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the role.
    /// </summary>
    public string Name { get; set; } = string.Empty;
}
