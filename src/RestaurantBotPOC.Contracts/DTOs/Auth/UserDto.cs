namespace RestaurantBotPOC.Contracts.DTOs.Auth;

/// <summary>
/// Data Transfer Object representing a user profile.
/// </summary>
public class UserDto
{
    /// <summary>
    /// Gets or sets the unique identifier of the user.
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Gets or sets the username.
    /// </summary>
    public string Username { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the email address.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the role metadata associated with the user.
    /// </summary>
    public RoleDto Role { get; set; } = null!;

    /// <summary>
    /// Gets or sets the associated restaurant identifier.
    /// </summary>
    public Guid? RestaurantId { get; set; }
}
