using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Restaurant;

namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Defines business services for managing restaurant profiles.
/// </summary>
public interface IRestaurantService
{
    /// <summary>
    /// Retrieves a restaurant profile by its identifier.
    /// </summary>
    Task<ApiResponse<RestaurantResponse>> GetByIdAsync(Guid id);

    /// <summary>
    /// Retrieves all active, non-deleted restaurant profiles.
    /// </summary>
    Task<ApiResponse<IReadOnlyList<RestaurantResponse>>> GetAllAsync();

    /// <summary>
    /// Creates a new restaurant profile.
    /// </summary>
    Task<ApiResponse<RestaurantResponse>> CreateAsync(CreateRestaurantRequest request);

    /// <summary>
    /// Updates an existing restaurant profile.
    /// </summary>
    Task<ApiResponse<RestaurantResponse>> UpdateAsync(Guid id, UpdateRestaurantRequest request);

    /// <summary>
    /// Deletes (soft-deletes) a restaurant profile.
    /// </summary>
    Task<ApiResponse<bool>> DeleteAsync(Guid id);
}
