using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RestaurantBotPOC.Api.Filters;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Tenant;

namespace RestaurantBotPOC.Api.Controllers;

/// <summary>
/// Handles tenant profile management operations.
/// </summary>
[ApiController]
[Route("api/tenants")]
[Authorize(Roles = "Admin,RestaurantOwner")]
public class TenantController : ControllerBase
{
    private readonly ITenantService _tenantService;

    public TenantController(ITenantService tenantService)
    {
        _tenantService = tenantService;
    }

    /// <summary>
    /// Creates a new tenant profile.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(ApiResponse<TenantResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Create([FromBody] CreateTenantRequest request)
    {
        var response = await _tenantService.CreateAsync(request);
        if (!response.Success)
        {
            return BadRequest(response);
        }
        return CreatedAtAction(nameof(GetById), new { id = response.Data!.Id }, response);
    }

    /// <summary>
    /// Retrieves all active tenants in the system.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<IReadOnlyList<TenantResponse>>))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetAll()
    {
        var response = await _tenantService.GetAllAsync();
        return Ok(response);
    }

    /// <summary>
    /// Retrieves a single tenant profile by its unique ID.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<TenantResponse>))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    [AuthorizeTenant(Roles = "RestaurantOwner")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var response = await _tenantService.GetByIdAsync(id);
        if (!response.Success)
        {
            return NotFound(response);
        }
        return Ok(response);
    }

    /// <summary>
    /// Updates an existing tenant profile.
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<TenantResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    [AuthorizeTenant(Roles = "RestaurantOwner")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTenantRequest request)
    {
        if (id != request.Id)
        {
            return BadRequest(ApiResponse<TenantResponse>.FailureResponse(
                new List<string> { "Route ID parameter does not match the request payload ID." },
                "Request ID mismatch."
            ));
        }

        var response = await _tenantService.UpdateAsync(id, request);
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
    /// Soft-deletes a tenant profile from the system.
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<bool>))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    [AuthorizeTenant(Roles = "RestaurantOwner")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var response = await _tenantService.DeleteAsync(id);
        if (!response.Success)
        {
            return NotFound(response);
        }
        return Ok(response);
    }
}
