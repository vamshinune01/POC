using Microsoft.AspNetCore.Mvc;

namespace RestaurantBotPOC.Api.Controllers;

/// <summary>
/// Handles base endpoints for service verification.
/// </summary>
[ApiController]
[Route("")]
public class RootController : ControllerBase
{
    /// <summary>
    /// Serves as the root status indicator of the API.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Get()
    {
        return Ok("RestaurantBotPOC API Running");
    }
}
