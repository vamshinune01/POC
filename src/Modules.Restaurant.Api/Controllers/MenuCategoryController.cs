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
/// Handles menu category management operations.
/// </summary>
[ApiController]
[Route("api/menucategories")]
[AuthorizeTenant(Roles = "RestaurantOwner")]
public class MenuCategoryController : ControllerBase
{
    private readonly IMenuCategoryService _categoryService;
    private readonly IValidator<CreateMenuCategoryRequest> _createValidator;
    private readonly IValidator<UpdateMenuCategoryRequest> _updateValidator;

    public MenuCategoryController(
        IMenuCategoryService categoryService,
        IValidator<CreateMenuCategoryRequest> createValidator,
        IValidator<UpdateMenuCategoryRequest> updateValidator)
    {
        _categoryService = categoryService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    /// <summary>
    /// Creates a new menu category.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(ApiResponse<MenuCategoryDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Create([FromBody] CreateMenuCategoryRequest request)
    {
        var validationResult = await _createValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var response = await _categoryService.CreateAsync(request);
        if (!response.Success)
        {
            return BadRequest(response);
        }

        return CreatedAtAction(nameof(GetById), new { id = response.Data!.Id }, response);
    }

    /// <summary>
    /// Retrieves all active menu categories for a specific restaurant.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<IReadOnlyList<MenuCategoryDto>>))]
    public async Task<IActionResult> GetAll([FromQuery] Guid tenantId)
    {
        var response = await _categoryService.GetAllAsync(tenantId);
        return Ok(response);
    }

    /// <summary>
    /// Retrieves a single menu category profile by its unique ID.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<MenuCategoryDto>))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetById(Guid id)
    {
        var response = await _categoryService.GetByIdAsync(id);
        if (!response.Success)
        {
            return NotFound(response);
        }
        return Ok(response);
    }

    /// <summary>
    /// Updates an existing menu category.
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<MenuCategoryDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMenuCategoryRequest request)
    {
        if (id != request.Id)
        {
            return BadRequest(ApiResponse<MenuCategoryDto>.FailureResponse(
                new List<string> { "Route ID does not match payload ID." },
                "Request ID mismatch."
            ));
        }

        var validationResult = await _updateValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var response = await _categoryService.UpdateAsync(id, request);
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
    /// Soft-deletes a menu category from the system.
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<bool>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Delete(Guid id)
    {
        var response = await _categoryService.DeleteAsync(id);
        if (!response.Success)
        {
            if (response.Errors.Any(e => e.Contains("active menu items")))
            {
                return BadRequest(response); // Business rule violation
            }
            return NotFound(response);
        }
        return Ok(response);
    }
}
