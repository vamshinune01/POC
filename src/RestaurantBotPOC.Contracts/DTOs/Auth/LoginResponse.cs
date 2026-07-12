namespace RestaurantBotPOC.Contracts.DTOs.Auth;

/// <summary>
/// Data returned upon successful authentication.
/// </summary>
public class LoginResponse
{
    /// <summary>
    /// Gets or sets the JWT access token.
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the details of the authenticated user.
    /// </summary>
    public UserDto User { get; set; } = null!;
}
