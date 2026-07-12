using AutoMapper;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Restaurant;
using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Domain.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements business services for managing restaurant profiles.
/// </summary>
public class RestaurantService : IRestaurantService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<RestaurantService> _logger;

    public RestaurantService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<RestaurantService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ApiResponse<RestaurantResponse>> GetByIdAsync(Guid id)
    {
        var restaurant = await _unitOfWork.Restaurants.GetByIdAsync(id);
        if (restaurant == null)
        {
            _logger.LogWarning("Restaurant with ID {Id} was not found.", id);
            return ApiResponse<RestaurantResponse>.FailureResponse(
                new List<string> { $"Restaurant with ID {id} was not found." },
                "Restaurant not found."
            );
        }

        _logger.LogInformation("Restaurant Retrieved with ID {Id}", id);
        var response = _mapper.Map<RestaurantResponse>(restaurant);
        return ApiResponse<RestaurantResponse>.SuccessResponse(response, "Restaurant retrieved successfully.");
    }

    public async Task<ApiResponse<IReadOnlyList<RestaurantResponse>>> GetAllAsync()
    {
        var restaurants = await _unitOfWork.Restaurants.GetAllAsync();
        _logger.LogInformation("Restaurant List Retrieved. Count: {Count}", restaurants.Count);

        var response = _mapper.Map<IReadOnlyList<RestaurantResponse>>(restaurants);
        return ApiResponse<IReadOnlyList<RestaurantResponse>>.SuccessResponse(response, "Restaurants retrieved successfully.");
    }

    public async Task<ApiResponse<RestaurantResponse>> CreateAsync(CreateRestaurantRequest request)
    {
        // 1. Business Rule: Duplicate name validation
        var exists = await _unitOfWork.Restaurants.ExistsByNameAsync(request.Name);
        if (exists)
        {
            _logger.LogWarning("Create restaurant failed. Duplicate name: '{Name}'", request.Name);
            return ApiResponse<RestaurantResponse>.FailureResponse(
                new List<string> { $"A restaurant with the name '{request.Name}' already exists." },
                "Duplicate name conflict."
            );
        }

        // 2. Map & Add
        var restaurant = _mapper.Map<Restaurant>(request);
        await _unitOfWork.Restaurants.AddAsync(restaurant);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Restaurant Created with ID {Id}, Name: {Name}", restaurant.Id, restaurant.Name);

        var response = _mapper.Map<RestaurantResponse>(restaurant);
        return ApiResponse<RestaurantResponse>.SuccessResponse(response, "Restaurant created successfully.");
    }

    public async Task<ApiResponse<RestaurantResponse>> UpdateAsync(Guid id, UpdateRestaurantRequest request)
    {
        // 1. Verify existence
        var restaurant = await _unitOfWork.Restaurants.GetByIdAsync(id);
        if (restaurant == null)
        {
            _logger.LogWarning("Update restaurant failed. Restaurant with ID {Id} not found.", id);
            return ApiResponse<RestaurantResponse>.FailureResponse(
                new List<string> { $"Restaurant with ID {id} was not found." },
                "Restaurant not found."
            );
        }

        // 2. Duplicate name validation
        var exists = await _unitOfWork.Restaurants.ExistsByNameAsync(request.Name, id);
        if (exists)
        {
            _logger.LogWarning("Update restaurant failed. Duplicate name conflict: '{Name}'", request.Name);
            return ApiResponse<RestaurantResponse>.FailureResponse(
                new List<string> { $"Another restaurant with the name '{request.Name}' already exists." },
                "Duplicate name conflict."
            );
        }

        // 3. Map values
        _mapper.Map(request, restaurant);
        
        // Ensure ID stays the same
        restaurant.Id = id;

        _unitOfWork.Restaurants.Update(restaurant);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Restaurant Updated with ID {Id}, Name: {Name}", restaurant.Id, restaurant.Name);

        var response = _mapper.Map<RestaurantResponse>(restaurant);
        return ApiResponse<RestaurantResponse>.SuccessResponse(response, "Restaurant updated successfully.");
    }

    public async Task<ApiResponse<bool>> DeleteAsync(Guid id)
    {
        // 1. Verify existence
        var restaurant = await _unitOfWork.Restaurants.GetByIdAsync(id);
        if (restaurant == null)
        {
            _logger.LogWarning("Delete restaurant failed. Restaurant with ID {Id} not found.", id);
            return ApiResponse<bool>.FailureResponse(
                new List<string> { $"Restaurant with ID {id} was not found." },
                "Restaurant not found."
            );
        }

        // 2. Delete (soft-delete under the hood)
        _unitOfWork.Restaurants.Delete(restaurant);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Restaurant Deleted with ID {Id}", id);
        return ApiResponse<bool>.SuccessResponse(true, "Restaurant deleted successfully.");
    }
}
