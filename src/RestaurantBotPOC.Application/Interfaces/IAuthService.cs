using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Auth;

namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Defines user authentication and validation workflows.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Authenticates a user using email and password.
    /// </summary>
    /// <param name="request">The login credentials.</param>
    /// <returns>An API response holding the LoginResponse DTO.</returns>
    Task<ApiResponse<LoginResponse>> LoginAsync(LoginRequest request);
}
