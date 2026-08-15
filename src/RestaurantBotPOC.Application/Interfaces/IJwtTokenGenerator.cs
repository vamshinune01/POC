using RestaurantBotPOC.Platform.Core.Entities;

namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Defines token generation services for authenticated users.
/// </summary>
public interface IJwtTokenGenerator
{
    /// <summary>
    /// Generates a signed JSON Web Token (JWT) containing user claims.
    /// </summary>
    /// <param name="user">The user entity to extract claims from.</param>
    /// <returns>A signed JWT token string.</returns>
    string GenerateToken(User user);
}
