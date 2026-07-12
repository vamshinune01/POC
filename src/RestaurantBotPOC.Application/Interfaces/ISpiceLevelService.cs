using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Menu;

namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Defines business services for managing spice levels.
/// </summary>
public interface ISpiceLevelService
{
    Task<ApiResponse<SpiceLevelDto>> GetByIdAsync(Guid id);
    Task<ApiResponse<IReadOnlyList<SpiceLevelDto>>> GetAllAsync();
}
