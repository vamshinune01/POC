using AutoMapper;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.RestaurantCustomer;
using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Domain.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements customer management workflows.
/// </summary>
public class CustomerService : ICustomerService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<CustomerService> _logger)
    {
        this._unitOfWork = unitOfWork;
        this._mapper = mapper;
        this._logger = _logger;
    }

    public async Task<ApiResponse<CustomerDto>> CreateAsync(CreateCustomerRequest request)
    {
        // 1. Validate restaurant exists
        var restaurant = await _unitOfWork.Tenants.GetByIdAsync(request.TenantId);
        if (restaurant == null)
        {
            return ApiResponse<CustomerDto>.FailureResponse(
                new List<string> { $"Tenant with ID {request.TenantId} does not exist." });
        }

        // 2. Validate email uniqueness within this restaurant
        var emailExists = await _unitOfWork.Customers.ExistsByEmailAsync(request.Email, request.TenantId);
        if (emailExists)
        {
            return ApiResponse<CustomerDto>.FailureResponse(
                new List<string> { $"A customer with email '{request.Email}' is already registered at this restaurant." });
        }

        // 3. Map and save entity
        var customer = _mapper.Map<RestaurantCustomer>(request);
        customer.CreatedBy = "System"; // In a real app, this would come from current user context

        await _unitOfWork.Customers.AddAsync(customer);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("RestaurantCustomer Created: ID {Id}, Email: {Email}, TenantId: {TenantId}", 
            customer.Id, customer.Email, customer.TenantId);

        var dto = _mapper.Map<CustomerDto>(customer);
        return ApiResponse<CustomerDto>.SuccessResponse(dto, "RestaurantCustomer profile created successfully.");
    }

    public async Task<ApiResponse<CustomerDto>> GetByIdAsync(Guid id)
    {
        var customer = await _unitOfWork.Customers.GetByIdAsync(id);
        if (customer == null || customer.IsDeleted)
        {
            return ApiResponse<CustomerDto>.FailureResponse(
                new List<string> { "RestaurantCustomer profile not found." });
        }

        var dto = _mapper.Map<CustomerDto>(customer);
        return ApiResponse<CustomerDto>.SuccessResponse(dto);
    }
}
