using System.ComponentModel.DataAnnotations;

namespace Modules.Restaurant.Contracts.DTOs.Dashboard;

/// <summary>
/// Request model for toggling restaurant availability (open/closed state).
/// </summary>
public class UpdateAvailabilityRequest
{
    /// <summary>
    /// Gets or sets a value indicating whether the restaurant is open and accepting orders.
    /// </summary>
    [Required]
    public bool IsOpen { get; set; }

    /// <summary>
    /// Gets or sets the message to display to customers when the restaurant is closed.
    /// Maximum 500 characters. Optional.
    /// </summary>
    [MaxLength(500)]
    public string? ClosedMessage { get; set; }
}
