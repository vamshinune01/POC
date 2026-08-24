using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Platform.Application.Interfaces;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Menu;

namespace Modules.Restaurant.Api.Controllers;

/// <summary>
/// Handles customer-facing menu browsing operations.
/// </summary>
[ApiController]
[Route("api/customer/menu")]
[AllowAnonymous]
public class CustomerMenuController : ControllerBase
{
    private readonly IMenuItemService _menuItemService;

    public CustomerMenuController(IMenuItemService menuItemService)
    {
        _menuItemService = menuItemService;
    }

    /// <summary>
    /// Retrieves the restaurant menu containing active categories and available items.
    /// </summary>
    /// <param name="tenantId">The identifier of the restaurant.</param>
    /// <param name="category">An optional filter to restrict results to a specific category name.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<CustomerMenuResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetMenu([FromQuery] Guid tenantId, [FromQuery] string? category)
    {
        if (tenantId == Guid.Empty)
        {
            return BadRequest(ApiResponse<CustomerMenuResponse>.FailureResponse(
                new List<string> { "Tenant ID is required." },
                "Missing required parameter."
            ));
        }

        var response = await _menuItemService.GetCustomerMenuAsync(tenantId, category);
        return Ok(response);
    }
}
