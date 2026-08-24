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
/// Handles menu add-on management operations.
/// </summary>
[ApiController]
[Route("api/addons")]
[AuthorizeTenant(Roles = "RestaurantOwner")]
public class AddOnController : ControllerBase
{
    private readonly IAddOnService _addOnService;
    private readonly IValidator<CreateAddOnRequest> _createValidator;
    private readonly IValidator<UpdateAddOnRequest> _updateValidator;

    public AddOnController(
        IAddOnService addOnService,
        IValidator<CreateAddOnRequest> createValidator,
        IValidator<UpdateAddOnRequest> updateValidator)
    {
        _addOnService = addOnService;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    /// <summary>
    /// Creates a new add-on choice option.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(ApiResponse<AddOnDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Create([FromBody] CreateAddOnRequest request)
    {
        var validationResult = await _createValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var response = await _addOnService.CreateAsync(request);
        if (!response.Success)
        {
            return BadRequest(response);
        }

        return CreatedAtAction(nameof(GetById), new { id = response.Data!.Id }, response);
    }

    /// <summary>
    /// Retrieves all active add-on options configured for a specific restaurant.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<IReadOnlyList<AddOnDto>>))]
    public async Task<IActionResult> GetAll([FromQuery] Guid tenantId)
    {
        var response = await _addOnService.GetAllAsync(tenantId);
        return Ok(response);
    }

    /// <summary>
    /// Retrieves a single add-on option detail by its unique ID.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<AddOnDto>))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetById(Guid id)
    {
        var response = await _addOnService.GetByIdAsync(id);
        if (!response.Success)
        {
            return NotFound(response);
        }
        return Ok(response);
    }

    /// <summary>
    /// Updates details of an existing add-on option.
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<AddOnDto>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateAddOnRequest request)
    {
        if (id != request.Id)
        {
            return BadRequest(ApiResponse<AddOnDto>.FailureResponse(
                new List<string> { "Route ID parameter does not match payload ID." },
                "Request ID mismatch."
            ));
        }

        var validationResult = await _updateValidator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            throw new ValidationException(validationResult.Errors);
        }

        var response = await _addOnService.UpdateAsync(id, request);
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
    /// Soft-deletes a menu add-on option from the system.
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<bool>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Delete(Guid id)
    {
        var response = await _addOnService.DeleteAsync(id);
        if (!response.Success)
        {
            if (response.Errors.Any(e => e.Contains("referenced by")))
            {
                return BadRequest(response); // Business rule check failed
            }
            return NotFound(response);
        }
        return Ok(response);
    }
}
