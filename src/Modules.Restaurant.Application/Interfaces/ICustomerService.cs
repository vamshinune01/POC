using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Customer;

namespace Modules.Restaurant.Application.Interfaces;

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
