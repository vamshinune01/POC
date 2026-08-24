using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Menu;

namespace Modules.Restaurant.Application.Interfaces;

/// <summary>
/// Defines business services for managing menu categories.
/// </summary>
public interface IMenuCategoryService
{
    Task<ApiResponse<MenuCategoryDto>> GetByIdAsync(Guid id);
    Task<ApiResponse<IReadOnlyList<MenuCategoryDto>>> GetAllAsync(Guid tenantId);
    Task<ApiResponse<MenuCategoryDto>> CreateAsync(CreateMenuCategoryRequest request);
    Task<ApiResponse<MenuCategoryDto>> UpdateAsync(Guid id, UpdateMenuCategoryRequest request);
    Task<ApiResponse<bool>> DeleteAsync(Guid id);
}
