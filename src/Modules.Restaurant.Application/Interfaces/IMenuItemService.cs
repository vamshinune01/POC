using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Menu;

namespace Modules.Restaurant.Application.Interfaces;

/// <summary>
/// Defines business services for managing menu items.
/// </summary>
public interface IMenuItemService
{
    Task<ApiResponse<MenuItemDto>> GetByIdAsync(Guid id);
    Task<ApiResponse<IReadOnlyList<MenuItemDto>>> GetAllAsync(Guid tenantId);
    Task<ApiResponse<IReadOnlyList<MenuItemDto>>> GetByCategoryAsync(Guid categoryId);
    Task<ApiResponse<MenuItemDto>> CreateAsync(CreateMenuItemRequest request);
    Task<ApiResponse<MenuItemDto>> UpdateAsync(Guid id, UpdateMenuItemRequest request);
    Task<ApiResponse<bool>> DeleteAsync(Guid id);
    Task<ApiResponse<CustomerMenuResponse>> GetCustomerMenuAsync(Guid tenantId, string? categoryName);
}
