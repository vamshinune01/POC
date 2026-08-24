using AutoMapper;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Menu;
using Modules.Restaurant.Domain.Interfaces;

namespace Modules.Restaurant.Application.Services;

/// <summary>
/// Implements business services for managing spice levels.
/// </summary>
public class SpiceLevelService : ISpiceLevelService
{
    private readonly IRestaurantUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public SpiceLevelService(IRestaurantUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<ApiResponse<SpiceLevelDto>> GetByIdAsync(Guid id)
    {
        var spiceLevel = await _unitOfWork.SpiceLevels.GetByIdAsync(id);
        if (spiceLevel == null)
        {
            return ApiResponse<SpiceLevelDto>.FailureResponse(
                new List<string> { $"Spice level with ID {id} was not found." },
                "Spice level not found."
            );
        }

        var response = _mapper.Map<SpiceLevelDto>(spiceLevel);
        return ApiResponse<SpiceLevelDto>.SuccessResponse(response, "Spice level retrieved successfully.");
    }

    public async Task<ApiResponse<IReadOnlyList<SpiceLevelDto>>> GetAllAsync()
    {
        var spiceLevels = await _unitOfWork.SpiceLevels.GetAllAsync();
        // Sort by display order
        var sorted = spiceLevels.OrderBy(s => s.DisplayOrder).ToList();
        var response = _mapper.Map<IReadOnlyList<SpiceLevelDto>>(sorted);
        return ApiResponse<IReadOnlyList<SpiceLevelDto>>.SuccessResponse(response, "Spice levels retrieved successfully.");
    }
}
