using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Restaurant;

namespace RestaurantBotPOC.Api.Controllers;

/// <summary>
/// Handles restaurant profile management operations.
/// </summary>
[ApiController]
[Route("api/restaurants")]
[Authorize(Roles = "Admin,RestaurantOwner")]
public class RestaurantController : ControllerBase
{
    private readonly IRestaurantService _restaurantService;

    public RestaurantController(IRestaurantService restaurantService)
    {
        _restaurantService = restaurantService;
    }

    /// <summary>
    /// Creates a new restaurant profile.
    /// </summary>
    /// <param name="request">The restaurant profile fields.</param>
    /// <returns>The created restaurant details.</returns>
    /// <remarks>
    /// Sample request:
    ///
    ///     POST /api/restaurants
    ///     {
    ///        "name": "Spicy Indian Bistro",
    ///        "description": "Authentic North &amp; South Indian cuisine.",
    ///        "phoneNumber": "555-019-2834",
    ///        "email": "bistro@spicyindian.com",
    ///        "website": "https://spicyindianbistro.com",
    ///        "addressLine1": "123 Curry Ave",
    ///        "city": "Austin",
    ///        "state": "Texas",
    ///        "postalCode": "78701",
    ///        "country": "USA",
    ///        "pickupEnabled": true,
    ///        "pickupPreparationTimeMinutes": 25,
    ///        "taxPercentage": 8.25,
    ///        "currency": "USD",
    ///        "timeZone": "Central Standard Time"
    ///     }
    ///
    /// </remarks>
    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(ApiResponse<RestaurantResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Create([FromBody] CreateRestaurantRequest request)
    {
        var response = await _restaurantService.CreateAsync(request);
        if (!response.Success)
        {
            return BadRequest(response);
        }
        return CreatedAtAction(nameof(GetById), new { id = response.Data!.Id }, response);
    }

    /// <summary>
    /// Retrieves all active restaurants in the system.
    /// </summary>
    /// <returns>A list of restaurants.</returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<IReadOnlyList<RestaurantResponse>>))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetAll()
    {
        var response = await _restaurantService.GetAllAsync();
        return Ok(response);
    }

    /// <summary>
    /// Retrieves a single restaurant profile by its unique ID.
    /// </summary>
    /// <param name="id">The Guid identifier of the restaurant.</param>
    /// <returns>The matching restaurant details.</returns>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<RestaurantResponse>))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetById(Guid id)
    {
        var response = await _restaurantService.GetByIdAsync(id);
        if (!response.Success)
        {
            return NotFound(response);
        }
        return Ok(response);
    }

    /// <summary>
    /// Updates an existing restaurant profile.
    /// </summary>
    /// <param name="id">The unique identifier of the restaurant profile.</param>
    /// <param name="request">The updated restaurant parameters.</param>
    /// <returns>The updated restaurant profile details.</returns>
    /// <remarks>
    /// Sample request:
    ///
    ///     PUT /api/restaurants/C3333333-3333-3333-3333-333333333333
    ///     {
    ///        "id": "C3333333-3333-3333-3333-333333333333",
    ///        "name": "Demo Indian Kitchen (Updated)",
    ///        "description": "Premium Indian Cuisine",
    ///        "phoneNumber": "555-555-1000",
    ///        "email": "demo@restaurantbot.com",
    ///        "website": "https://demoindiankitchen.com",
    ///        "addressLine1": "456 Main St",
    ///        "city": "Dallas",
    ///        "state": "Texas",
    ///        "postalCode": "75201",
    ///        "country": "USA",
    ///        "pickupEnabled": true,
    ///        "pickupPreparationTimeMinutes": 15,
    ///        "taxPercentage": 8.25,
    ///        "currency": "USD",
    ///        "timeZone": "Central Standard Time",
    ///        "isActive": true
    ///     }
    ///
    /// </remarks>
    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<RestaurantResponse>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateRestaurantRequest request)
    {
        if (id != request.Id)
        {
            return BadRequest(ApiResponse<RestaurantResponse>.FailureResponse(
                new List<string> { "Route ID parameter does not match the request payload ID." },
                "Request ID mismatch."
            ));
        }

        var response = await _restaurantService.UpdateAsync(id, request);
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
    /// Soft-deletes a restaurant profile from the system.
    /// </summary>
    /// <param name="id">The unique identifier of the restaurant profile to delete.</param>
    /// <returns>True if the operation succeeded.</returns>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<bool>))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status401Unauthorized, Type = typeof(BaseResponse))]
    [ProducesResponseType(StatusCodes.Status403Forbidden, Type = typeof(BaseResponse))]
    public async Task<IActionResult> Delete(Guid id)
    {
        var response = await _restaurantService.DeleteAsync(id);
        if (!response.Success)
        {
            return NotFound(response);
        }
        return Ok(response);
    }
}
