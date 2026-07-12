namespace RestaurantBotPOC.Contracts.Common;

/// <summary>
/// Core structure returned by all API operations.
/// </summary>
public class BaseResponse
{
    /// <summary>
    /// Gets or sets a value indicating whether the request was successful.
    /// </summary>
    public bool Success { get; set; } = true;

    /// <summary>
    /// Gets or sets a description message for the API response.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a list of error details (e.g., validation failures or system exception info).
    /// </summary>
    public List<string> Errors { get; set; } = new();
}
