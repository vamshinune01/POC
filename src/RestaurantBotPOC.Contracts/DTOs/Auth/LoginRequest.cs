namespace RestaurantBotPOC.Contracts.DTOs.Auth;

/// <summary>
/// Credentials used to request an authentication token.
/// </summary>
public class LoginRequest
{
    /// <summary>
    /// Gets or sets the email address.
    /// </summary>
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the plain-text password.
    /// </summary>
    public string Password { get; set; } = string.Empty;
}
