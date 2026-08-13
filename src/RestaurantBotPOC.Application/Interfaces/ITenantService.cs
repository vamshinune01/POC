using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Tenant;

namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Defines business services for managing tenant profiles.
/// </summary>
public interface ITenantService
{
    /// <summary>
    /// Retrieves a tenant profile by its identifier.
    /// </summary>
    Task<ApiResponse<TenantResponse>> GetByIdAsync(Guid id);

    /// <summary>
    /// Retrieves all active, non-deleted tenant profiles.
    /// </summary>
    Task<ApiResponse<IReadOnlyList<TenantResponse>>> GetAllAsync();

    /// <summary>
    /// Creates a new tenant profile.
    /// </summary>
    Task<ApiResponse<TenantResponse>> CreateAsync(CreateTenantRequest request);

    /// <summary>
    /// Updates an existing tenant profile.
    /// </summary>
    Task<ApiResponse<TenantResponse>> UpdateAsync(Guid id, UpdateTenantRequest request);

    /// <summary>
    /// Deletes (soft-deletes) a tenant profile.
    /// </summary>
    Task<ApiResponse<bool>> DeleteAsync(Guid id);
}
