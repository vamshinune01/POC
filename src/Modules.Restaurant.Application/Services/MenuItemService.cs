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
/// Implements business services for managing menu items.
/// </summary>
public class MenuItemService : IMenuItemService
{
    private readonly IRestaurantUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<MenuItemService> _logger;
    private readonly ITenantContext _tenantContext;

    public MenuItemService(
        IRestaurantUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<MenuItemService> logger,
        ITenantContext tenantContext)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
        _tenantContext = tenantContext;
    }

    public async Task<ApiResponse<MenuItemDto>> GetByIdAsync(Guid id)
    {
        // Load with includes
        var itemsResult = await _unitOfWork.MenuItems.GetPagedAsync(
            1, 1, m => m.Id == id, null, "MenuItemSpiceLevels.SpiceLevel,MenuItemAddOns.AddOn");

        var menuItem = itemsResult.Items.FirstOrDefault();
        if (menuItem == null)
        {
            _logger.LogWarning("Menu item with ID {Id} was not found.", id);
            return ApiResponse<MenuItemDto>.FailureResponse(
                new List<string> { $"Menu item with ID {id} was not found." },
                "Menu item not found."
            );
        }

        var response = _mapper.Map<MenuItemDto>(menuItem);
        return ApiResponse<MenuItemDto>.SuccessResponse(response, "Menu item retrieved successfully.");
    }

    public async Task<ApiResponse<IReadOnlyList<MenuItemDto>>> GetAllAsync(Guid tenantId)
    {
        var itemsResult = await _unitOfWork.MenuItems.GetPagedAsync(
            1, int.MaxValue, m => m.TenantId == tenantId, null, "MenuItemSpiceLevels.SpiceLevel,MenuItemAddOns.AddOn");

        var response = _mapper.Map<IReadOnlyList<MenuItemDto>>(itemsResult.Items);
        return ApiResponse<IReadOnlyList<MenuItemDto>>.SuccessResponse(response, "Menu items retrieved successfully.");
    }

    public async Task<ApiResponse<IReadOnlyList<MenuItemDto>>> GetByCategoryAsync(Guid categoryId)
    {
        var menuItems = await _unitOfWork.MenuItems.GetByCategoryAsync(categoryId);
        var response = _mapper.Map<IReadOnlyList<MenuItemDto>>(menuItems);
        return ApiResponse<IReadOnlyList<MenuItemDto>>.SuccessResponse(response, "Menu items retrieved successfully.");
    }

    public async Task<ApiResponse<MenuItemDto>> CreateAsync(CreateMenuItemRequest request)
    {
        // 1. Business Rule: Menu Item name must be unique within the category
        var exists = await _unitOfWork.MenuItems.ExistsByNameAsync(request.Name, request.CategoryId);
        if (exists)
        {
            _logger.LogWarning("Create menu item failed. Duplicate name '{Name}' in category {CategoryId}", request.Name, request.CategoryId);
            return ApiResponse<MenuItemDto>.FailureResponse(
                new List<string> { $"A menu item named '{request.Name}' already exists in this category." },
                "Duplicate menu item name conflict."
            );
        }

        // 2. Map core entity - TenantId comes from the already-validated ambient context
        // (AuthorizeTenantAttribute), never trusted from the request body directly.
        var menuItem = _mapper.Map<MenuItem>(request);
        menuItem.TenantId = _tenantContext.TenantId!.Value;

        // 3. Link Spice Levels
        if (request.SpiceLevelIds != null)
        {
            foreach (var spiceLevelId in request.SpiceLevelIds)
            {
                menuItem.MenuItemSpiceLevels.Add(new MenuItemSpiceLevel
                {
                    SpiceLevelId = spiceLevelId,
                    MenuItemId = menuItem.Id
                });
            }
        }

        // 4. Link Add Ons
        if (request.AddOnIds != null)
        {
            foreach (var addOnId in request.AddOnIds)
            {
                menuItem.MenuItemAddOns.Add(new MenuItemAddOn
                {
                    AddOnId = addOnId,
                    MenuItemId = menuItem.Id
                });
            }
        }

        await _unitOfWork.MenuItems.AddAsync(menuItem);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Menu Item Created: ID {Id}, Name: {Name}", menuItem.Id, menuItem.Name);

        // Reload with relationships to return complete DTO
        return await GetByIdAsync(menuItem.Id);
    }

    public async Task<ApiResponse<MenuItemDto>> UpdateAsync(Guid id, UpdateMenuItemRequest request)
    {
        // 1. Fetch menu item with relationships
        var itemsResult = await _unitOfWork.MenuItems.GetPagedAsync(
            1, 1, m => m.Id == id, null, "MenuItemSpiceLevels,MenuItemAddOns");

        var menuItem = itemsResult.Items.FirstOrDefault();
        if (menuItem == null)
        {
            _logger.LogWarning("Update menu item failed. Menu item with ID {Id} not found.", id);
            return ApiResponse<MenuItemDto>.FailureResponse(
                new List<string> { $"Menu item with ID {id} was not found." },
                "Menu item not found."
            );
        }

        // 2. Business Rule: Unique name in category
        var exists = await _unitOfWork.MenuItems.ExistsByNameAsync(request.Name, request.CategoryId, id);
        if (exists)
        {
            _logger.LogWarning("Update menu item failed. Duplicate name conflict: '{Name}' in category {CategoryId}", request.Name, request.CategoryId);
            return ApiResponse<MenuItemDto>.FailureResponse(
                new List<string> { $"Another menu item named '{request.Name}' already exists in this category." },
                "Duplicate menu item name conflict."
            );
        }

        // 3. Map properties
        _logger.LogInformation("DEBUG - Before Map: MenuItemAddOns count = {Count}", menuItem.MenuItemAddOns.Count);
        _mapper.Map(request, menuItem);
        _logger.LogInformation("DEBUG - After Map: MenuItemAddOns count = {Count}", menuItem.MenuItemAddOns.Count);
        menuItem.Id = id;

        // 4. Sync Spice Levels
        menuItem.MenuItemSpiceLevels.Clear();
        if (request.SpiceLevelIds != null)
        {
            foreach (var spiceLevelId in request.SpiceLevelIds)
            {
                menuItem.MenuItemSpiceLevels.Add(new MenuItemSpiceLevel
                {
                    SpiceLevelId = spiceLevelId,
                    MenuItemId = menuItem.Id
                });
            }
        }

        // 5. Sync Add-ons
        menuItem.MenuItemAddOns.Clear();
        if (request.AddOnIds != null)
        {
            foreach (var addOnId in request.AddOnIds)
            {
                menuItem.MenuItemAddOns.Add(new MenuItemAddOn
                {
                    AddOnId = addOnId,
                    MenuItemId = menuItem.Id
                });
            }
        }

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Menu Item Updated: ID {Id}, Name: {Name}", menuItem.Id, menuItem.Name);

        return await GetByIdAsync(menuItem.Id);
    }

    public async Task<ApiResponse<bool>> DeleteAsync(Guid id)
    {
        var menuItem = await _unitOfWork.MenuItems.GetByIdAsync(id);
        if (menuItem == null)
        {
            _logger.LogWarning("Delete menu item failed. Menu item with ID {Id} not found.", id);
            return ApiResponse<bool>.FailureResponse(
                new List<string> { $"Menu item with ID {id} was not found." },
                "Menu item not found."
            );
        }

        _unitOfWork.MenuItems.Delete(menuItem);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Menu Item Deleted: ID {Id}", id);
        return ApiResponse<bool>.SuccessResponse(true, "Menu item deleted successfully.");
    }

    public async Task<ApiResponse<CustomerMenuResponse>> GetCustomerMenuAsync(Guid tenantId, string? categoryName)
    {
        // 1. Fetch active categories for the restaurant
        var categoriesResult = await _unitOfWork.MenuCategories.GetPagedAsync(
            1, 100,
            c => c.TenantId == tenantId && c.IsActive && !c.IsDeleted &&
                 (string.IsNullOrEmpty(categoryName) || c.Name.ToLower() == categoryName.ToLower()),
            null,
            null
        );

        var categories = categoriesResult.Items;

        // 2. Fetch available items for the restaurant
        var itemsResult = await _unitOfWork.MenuItems.GetPagedAsync(
            1, 1000,
            m => m.TenantId == tenantId && m.IsAvailable && !m.IsDeleted &&
                 (string.IsNullOrEmpty(categoryName) || categories.Select(c => c.Id).Contains(m.CategoryId)),
            null,
            "MenuItemSpiceLevels.SpiceLevel,MenuItemAddOns.AddOn"
        );

        var response = new CustomerMenuResponse
        {
            Categories = _mapper.Map<List<MenuCategoryDto>>(categories.ToList()),
            MenuItems = _mapper.Map<List<MenuItemDto>>(itemsResult.Items.ToList())
        };

        return ApiResponse<CustomerMenuResponse>.SuccessResponse(response);
    }
}
