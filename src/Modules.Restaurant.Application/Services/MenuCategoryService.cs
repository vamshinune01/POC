using AutoMapper;
using Microsoft.Extensions.Logging;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Menu;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Application.Services;

/// <summary>
/// Implements business services for managing menu categories.
/// </summary>
public class MenuCategoryService : IMenuCategoryService
{
    private readonly IRestaurantUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<MenuCategoryService> _logger;
    private readonly ITenantContext _tenantContext;

    public MenuCategoryService(
        IRestaurantUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<MenuCategoryService> logger,
        ITenantContext tenantContext)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
        _tenantContext = tenantContext;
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

    public async Task<ApiResponse<IReadOnlyList<MenuCategoryDto>>> GetAllAsync(Guid tenantId)
    {
        var categories = await _unitOfWork.MenuCategories.FindAsync(c => c.TenantId == tenantId);
        var response = _mapper.Map<IReadOnlyList<MenuCategoryDto>>(categories);
        return ApiResponse<IReadOnlyList<MenuCategoryDto>>.SuccessResponse(response, "Menu categories retrieved successfully.");
    }

    public async Task<ApiResponse<MenuCategoryDto>> CreateAsync(CreateMenuCategoryRequest request)
    {
        // The caller's target tenant was already resolved and validated by AuthorizeTenantAttribute
        // (from the route/DTO, cross-checked against JWT claims + DB membership) and set as the
        // ambient context - use that validated value for the write, not request.TenantId directly,
        // which the attacker fully controls and must not be trusted as-is.
        var tenantId = _tenantContext.TenantId!.Value;

        // 1. Business Rule: Tenant cannot create duplicate categories
        var exists = await _unitOfWork.MenuCategories.ExistsByNameAsync(request.Name, tenantId);
        if (exists)
        {
            _logger.LogWarning("Create category failed. Duplicate name '{Name}' in restaurant {TenantId}", request.Name, tenantId);
            return ApiResponse<MenuCategoryDto>.FailureResponse(
                new List<string> { $"A menu category named '{request.Name}' already exists in this restaurant." },
                "Duplicate category name conflict."
            );
        }

        // 2. Map & Add
        var category = _mapper.Map<MenuCategory>(request);
        category.TenantId = tenantId;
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
        var exists = await _unitOfWork.MenuCategories.ExistsByNameAsync(request.Name, request.TenantId, id);
        if (exists)
        {
            _logger.LogWarning("Update category failed. Duplicate name conflict: '{Name}' in restaurant {TenantId}", request.Name, request.TenantId);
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
