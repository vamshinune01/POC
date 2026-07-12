namespace RestaurantBotPOC.Contracts.Common;

/// <summary>
/// API response wrapper including a data payload.
/// </summary>
/// <typeparam name="T">The type of the data returned.</typeparam>
public class ApiResponse<T> : BaseResponse
{
    /// <summary>
    /// Gets or sets the data returned from the API.
    /// </summary>
    public T? Data { get; set; }

    /// <summary>
    /// Static helper to construct a successful ApiResponse.
    /// </summary>
    public static ApiResponse<T> SuccessResponse(T data, string message = "")
    {
        return new ApiResponse<T>
        {
            Success = true,
            Message = message,
            Data = data
        };
    }

    /// <summary>
    /// Static helper to construct a failed ApiResponse.
    /// </summary>
    public static ApiResponse<T> FailureResponse(List<string> errors, string message = "An error occurred.")
    {
        return new ApiResponse<T>
        {
            Success = false,
            Message = message,
            Errors = errors,
            Data = default
        };
    }
}
