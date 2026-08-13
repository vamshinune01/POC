using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.RestaurantCustomer;

namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Service contract for RestaurantCustomer management.
/// </summary>
public interface ICustomerService
{
    /// <summary>
    /// Creates a new customer profile.
    /// </summary>
    Task<ApiResponse<CustomerDto>> CreateAsync(CreateCustomerRequest request);

    /// <summary>
    /// Retrieves a customer profile by identifier.
    /// </summary>
    Task<ApiResponse<CustomerDto>> GetByIdAsync(Guid id);
}
