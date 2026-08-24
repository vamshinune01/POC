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
/// Handles retrieving configurable spice levels.
/// </summary>
[ApiController]
[Route("api/spicelevels")]
[Authorize]
public class SpiceLevelController : ControllerBase
{
    private readonly ISpiceLevelService _spiceLevelService;

    public SpiceLevelController(ISpiceLevelService spiceLevelService)
    {
        _spiceLevelService = spiceLevelService;
    }

    /// <summary>
    /// Retrieves all configured spice level options sorted by display order.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<IReadOnlyList<SpiceLevelDto>>))]
    public async Task<IActionResult> GetAll()
    {
        var response = await _spiceLevelService.GetAllAsync();
        return Ok(response);
    }

    /// <summary>
    /// Retrieves a single spice level by its unique ID.
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ApiResponse<SpiceLevelDto>))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(BaseResponse))]
    public async Task<IActionResult> GetById(Guid id)
    {
        var response = await _spiceLevelService.GetByIdAsync(id);
        if (!response.Success)
        {
            return NotFound(response);
        }
        return Ok(response);
    }
}
