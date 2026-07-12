using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Menu;

namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Defines business services for managing menu categories.
/// </summary>
public interface IMenuCategoryService
{
    Task<ApiResponse<MenuCategoryDto>> GetByIdAsync(Guid id);
    Task<ApiResponse<IReadOnlyList<MenuCategoryDto>>> GetAllAsync(Guid restaurantId);
    Task<ApiResponse<MenuCategoryDto>> CreateAsync(CreateMenuCategoryRequest request);
    Task<ApiResponse<MenuCategoryDto>> UpdateAsync(Guid id, UpdateMenuCategoryRequest request);
    Task<ApiResponse<bool>> DeleteAsync(Guid id);
}
