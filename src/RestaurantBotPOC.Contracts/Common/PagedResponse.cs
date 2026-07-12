namespace RestaurantBotPOC.Contracts.Common;

/// <summary>
/// API response wrapper for paginated collections.
/// </summary>
/// <typeparam name="T">The type of the elements in the paginated collection.</typeparam>
public class PagedResponse<T> : ApiResponse<IReadOnlyList<T>>
{
    /// <summary>
    /// Gets or sets the page number of the returned data.
    /// </summary>
    public int PageNumber { get; set; }

    /// <summary>
    /// Gets or sets the size of the page.
    /// </summary>
    public int PageSize { get; set; }

    /// <summary>
    /// Gets or sets the total number of pages.
    /// </summary>
    public int TotalPages { get; set; }

    /// <summary>
    /// Gets or sets the total number of records.
    /// </summary>
    public int TotalRecords { get; set; }

    /// <summary>
    /// Static helper to construct a successful PagedResponse.
    /// </summary>
    public static PagedResponse<T> PagedSuccessResponse(IReadOnlyList<T> data, int pageNumber, int pageSize, int totalRecords, string message = "")
    {
        var totalPages = (int)Math.Ceiling(totalRecords / (double)pageSize);
        return new PagedResponse<T>
        {
            Success = true,
            Message = message,
            Data = data,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalRecords = totalRecords,
            TotalPages = totalPages
        };
    }
}
