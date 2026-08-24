using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Menu;

namespace Modules.Restaurant.Application.Interfaces;

/// <summary>
/// Defines business services for managing menu add-ons.
/// </summary>
public interface IAddOnService
{
    Task<ApiResponse<AddOnDto>> GetByIdAsync(Guid id);
    Task<ApiResponse<IReadOnlyList<AddOnDto>>> GetAllAsync(Guid tenantId);
    Task<ApiResponse<AddOnDto>> CreateAsync(CreateAddOnRequest request);
    Task<ApiResponse<AddOnDto>> UpdateAsync(Guid id, UpdateAddOnRequest request);
    Task<ApiResponse<bool>> DeleteAsync(Guid id);
}
