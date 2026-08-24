using AutoMapper;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.RestaurantCustomer;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements customer management workflows.
/// </summary>
public class CustomerService : ICustomerService
{
    private readonly IRestaurantUnitOfWork _unitOfWork;
    private readonly ITenantRepository _tenantRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<CustomerService> _logger;
    private readonly ITenantContext _tenantContext;
    private readonly IOtpService _otpService;

    public CustomerService(
        IRestaurantUnitOfWork unitOfWork,
        ITenantRepository tenantRepository,
        IMapper mapper,
        ILogger<CustomerService> _logger,
        ITenantContext tenantContext,
        IOtpService otpService)
    {
        this._unitOfWork = unitOfWork;
        this._tenantRepository = tenantRepository;
        this._mapper = mapper;
        this._logger = _logger;
        this._tenantContext = tenantContext;
        this._otpService = otpService;
    }

    public async Task<ApiResponse<CustomerDto>> CreateAsync(CreateCustomerRequest request)
    {
        // 1. Validate restaurant exists
        var restaurant = await _tenantRepository.GetByIdAsync(request.TenantId);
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
        RestaurantCustomer? customer;

        if (_tenantContext.TenantId.HasValue)
        {
            customer = await _unitOfWork.Customers.GetByIdAsync(id);
        }
        else
        {
            // Anonymous customer-facing endpoint: tenant isn't known yet, so this bypasses the
            // tenant filter deliberately and establishes context from the resolved customer.
            var matches = await _unitOfWork.Customers.FindIgnoringTenantScopeAsync(c => c.Id == id && !c.IsDeleted);
            customer = matches.FirstOrDefault();
            if (customer != null)
            {
                _tenantContext.SetTenantId(customer.TenantId);
            }
        }

        if (customer == null || customer.IsDeleted)
        {
            return ApiResponse<CustomerDto>.FailureResponse(
                new List<string> { "RestaurantCustomer profile not found." });
        }

        // A GUID existing within the resolved tenant is not authorization by itself - confirm the
        // caller's current session is OTP-verified for this specific customer's real phone number,
        // closing the IDOR gap where any caller who knows/guesses a RestaurantCustomerId could
        // view another customer's profile (name/phone/email).
        if (!await _otpService.IsPhoneVerifiedAsync(customer.PhoneNumber, customer.TenantId))
        {
            return ApiResponse<CustomerDto>.FailureResponse(
                new List<string> { "Phone verification required. Please verify your phone number via OTP before accessing this resource." });
        }

        var dto = _mapper.Map<CustomerDto>(customer);
        return ApiResponse<CustomerDto>.SuccessResponse(dto);
    }
}
