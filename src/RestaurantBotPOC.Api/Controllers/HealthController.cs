using Microsoft.AspNetCore.Mvc;

namespace RestaurantBotPOC.Api.Controllers;

/// <summary>
/// Service health validation controller.
/// </summary>
[ApiController]
[Route("health")]
public class HealthController : ControllerBase
{
    /// <summary>
    /// Checks the running status of the API service.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetHealth()
    {
        return Ok(new { status = "Healthy" });
    }
}
