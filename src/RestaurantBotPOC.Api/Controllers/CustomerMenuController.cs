using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Menu;

namespace RestaurantBotPOC.Api.Controllers;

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
    /// <param name="restaurantId">The identifier of the restaurant.</param>
    /// <param name="category">An optional filter to restrict results to a specific category name.</param>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<CustomerMenuResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetMenu([FromQuery] Guid restaurantId, [FromQuery] string? category)
    {
        if (restaurantId == Guid.Empty)
        {
            return BadRequest(ApiResponse<CustomerMenuResponse>.FailureResponse(
                new List<string> { "Restaurant ID is required." },
                "Missing required parameter."
            ));
        }

        var response = await _menuItemService.GetCustomerMenuAsync(restaurantId, category);
        return Ok(response);
    }
}
