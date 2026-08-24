using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Menu;

namespace Modules.Restaurant.Application.Interfaces;

/// <summary>
/// Defines business services for managing spice levels.
/// </summary>
public interface ISpiceLevelService
{
    Task<ApiResponse<SpiceLevelDto>> GetByIdAsync(Guid id);
    Task<ApiResponse<IReadOnlyList<SpiceLevelDto>>> GetAllAsync();
}
