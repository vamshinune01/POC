using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Interfaces;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Menu;

using Modules.Restaurant.Api.Filters;

namespace Modules.Restaurant.Api.Controllers;

/// <summary>
/// Handles menu item management operations.
/// </summary>
[ApiController]
[Route("api/menuitems")]
[AuthorizeTenant(Roles = "RestaurantOwner")]
public class MenuItemController : ControllerBase
{
    private readonly IMenuItemService _menuItemService;
    private readonly IValidator<CreateMenuItemRequest> _createValidator;
    private readonly IValidator<UpdateMenuItemRequest> _updateValidator;

    public MenuItemController(
        IMenuItemService menuItemService,
        IValidator<CreateMenuItemRequest> createValidator,
        IValidator<UpdateMenuItemRequest> updateValidator)
    {
        _menuItemService = menuItemService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    /// <summary>
    /// Creates a new menu item.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(ApiResponse<MenuItemDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Create([FromBody] CreateMenuItemRequest request)
    {
        var validationResult = await _createValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var response = await _menuItemService.CreateAsync(request);
        if (!response.Success)
        {
            return BadRequest(response);
        }

        return CreatedAtAction(nameof(GetById), new { id = response.Data!.Id }, response);
    }

    /// <summary>
    /// Retrieves all active menu items for a specific restaurant.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<IReadOnlyList<MenuItemDto>>))]
    public async Task<IActionResult> GetAll([FromQuery] Guid tenantId)
    {
        var response = await _menuItemService.GetAllAsync(tenantId);
        return Ok(response);
    }

    /// <summary>
    /// Retrieves a single menu item by its unique ID.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<MenuItemDto>))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetById(Guid id)
    {
        var response = await _menuItemService.GetByIdAsync(id);
        if (!response.Success)
        {
            return NotFound(response);
        }
        return Ok(response);
    }

    /// <summary>
    /// Retrieves active menu items grouped under a specified category.
    /// </summary>
    [HttpGet("category/{categoryId}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<IReadOnlyList<MenuItemDto>>))]
    public async Task<IActionResult> GetByCategory(Guid categoryId)
    {
        var response = await _menuItemService.GetByCategoryAsync(categoryId);
        return Ok(response);
    }

    /// <summary>
    /// Updates an existing menu item.
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<MenuItemDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMenuItemRequest request)
    {
        if (id != request.Id)
        {
            return BadRequest(ApiResponse<MenuItemDto>.FailureResponse(
                new List<string> { "Route ID parameter does not match payload ID." },
                "Request ID mismatch."
            ));
        }

        var validationResult = await _updateValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var response = await _menuItemService.UpdateAsync(id, request);
        if (!response.Success)
        {
            if (response.Errors.Any(e => e.Contains("was not found")))
            {
                return NotFound(response);
            }
            return BadRequest(response);
        }

        return Ok(response);
    }

    /// <summary>
    /// Soft-deletes a menu item from the system.
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<bool>))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Delete(Guid id)
    {
        var response = await _menuItemService.DeleteAsync(id);
        if (!response.Success)
        {
            return NotFound(response);
        }
        return Ok(response);
    }
}
