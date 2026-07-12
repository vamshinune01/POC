using AutoMapper;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Menu;
using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Domain.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements business services for managing menu categories.
/// </summary>
public class MenuCategoryService : IMenuCategoryService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<MenuCategoryService> _logger;

    public MenuCategoryService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<MenuCategoryService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ApiResponse<MenuCategoryDto>> GetByIdAsync(Guid id)
    {
        var category = await _unitOfWork.MenuCategories.GetByIdAsync(id);
        if (category == null)
        {
            _logger.LogWarning("Menu category with ID {Id} was not found.", id);
            return ApiResponse<MenuCategoryDto>.FailureResponse(
                new List<string> { $"Menu category with ID {id} was not found." },
                "Category not found."
            );
        }

        var response = _mapper.Map<MenuCategoryDto>(category);
        return ApiResponse<MenuCategoryDto>.SuccessResponse(response, "Menu category retrieved successfully.");
    }

    public async Task<ApiResponse<IReadOnlyList<MenuCategoryDto>>> GetAllAsync(Guid restaurantId)
    {
        var categories = await _unitOfWork.MenuCategories.FindAsync(c => c.RestaurantId == restaurantId);
        var response = _mapper.Map<IReadOnlyList<MenuCategoryDto>>(categories);
        return ApiResponse<IReadOnlyList<MenuCategoryDto>>.SuccessResponse(response, "Menu categories retrieved successfully.");
    }

    public async Task<ApiResponse<MenuCategoryDto>> CreateAsync(CreateMenuCategoryRequest request)
    {
        // 1. Business Rule: Restaurant cannot create duplicate categories
        var exists = await _unitOfWork.MenuCategories.ExistsByNameAsync(request.Name, request.RestaurantId);
        if (exists)
        {
            _logger.LogWarning("Create category failed. Duplicate name '{Name}' in restaurant {RestaurantId}", request.Name, request.RestaurantId);
            return ApiResponse<MenuCategoryDto>.FailureResponse(
                new List<string> { $"A menu category named '{request.Name}' already exists in this restaurant." },
                "Duplicate category name conflict."
            );
        }

        // 2. Map & Add
        var category = _mapper.Map<MenuCategory>(request);
        await _unitOfWork.MenuCategories.AddAsync(category);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Category Created: ID {Id}, Name: {Name}", category.Id, category.Name);

        var response = _mapper.Map<MenuCategoryDto>(category);
        return ApiResponse<MenuCategoryDto>.SuccessResponse(response, "Menu category created successfully.");
    }

    public async Task<ApiResponse<MenuCategoryDto>> UpdateAsync(Guid id, UpdateMenuCategoryRequest request)
    {
        // 1. Fetch category
        var category = await _unitOfWork.MenuCategories.GetByIdAsync(id);
        if (category == null)
        {
            _logger.LogWarning("Update category failed. Category with ID {Id} not found.", id);
            return ApiResponse<MenuCategoryDto>.FailureResponse(
                new List<string> { $"Menu category with ID {id} was not found." },
                "Category not found."
            );
        }

        // 2. Duplicate validation
        var exists = await _unitOfWork.MenuCategories.ExistsByNameAsync(request.Name, request.RestaurantId, id);
        if (exists)
        {
            _logger.LogWarning("Update category failed. Duplicate name conflict: '{Name}' in restaurant {RestaurantId}", request.Name, request.RestaurantId);
            return ApiResponse<MenuCategoryDto>.FailureResponse(
                new List<string> { $"Another category named '{request.Name}' already exists in this restaurant." },
                "Duplicate category name conflict."
            );
        }

        // 3. Map properties
        _mapper.Map(request, category);
        category.Id = id;

        _unitOfWork.MenuCategories.Update(category);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Category Updated: ID {Id}, Name: {Name}", category.Id, category.Name);

        var response = _mapper.Map<MenuCategoryDto>(category);
        return ApiResponse<MenuCategoryDto>.SuccessResponse(response, "Menu category updated successfully.");
    }

    public async Task<ApiResponse<bool>> DeleteAsync(Guid id)
    {
        // 1. Fetch category
        var category = await _unitOfWork.MenuCategories.GetByIdAsync(id);
        if (category == null)
        {
            _logger.LogWarning("Delete category failed. Category with ID {Id} not found.", id);
            return ApiResponse<bool>.FailureResponse(
                new List<string> { $"Menu category with ID {id} was not found." },
                "Category not found."
            );
        }

        // 2. Business Rule: Cannot delete category if active menu items exist
        var hasActiveItems = await _unitOfWork.MenuItems.HasActiveItemsAsync(id);
        if (hasActiveItems)
        {
            _logger.LogWarning("Delete category failed. Category {Id} contains active menu items.", id);
            return ApiResponse<bool>.FailureResponse(
                new List<string> { "Cannot delete category because it contains active menu items." },
                "Cannot delete category with active menu items."
            );
        }

        // 3. Delete (soft-delete under the hood)
        _unitOfWork.MenuCategories.Delete(category);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Category Deleted: ID {Id}", id);
        return ApiResponse<bool>.SuccessResponse(true, "Menu category deleted successfully.");
    }
}
