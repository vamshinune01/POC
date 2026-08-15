using AutoMapper;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Tenant;
using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Domain.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements business services for managing tenant profiles.
/// </summary>
public class TenantService : ITenantService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<TenantService> _logger;

    public TenantService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<TenantService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ApiResponse<TenantResponse>> GetByIdAsync(Guid id)
    {
        var tenant = await _unitOfWork.Tenants.GetByIdAsync(id);
        if (tenant == null)
        {
            _logger.LogWarning("Tenant with ID {Id} was not found.", id);
            return ApiResponse<TenantResponse>.FailureResponse(
                new List<string> { $"Tenant with ID {id} was not found." },
                "Tenant not found."
            );
        }

        _logger.LogInformation("Tenant Retrieved with ID {Id}", id);
        var response = _mapper.Map<TenantResponse>(tenant);
        return ApiResponse<TenantResponse>.SuccessResponse(response, "Tenant retrieved successfully.");
    }

    public async Task<ApiResponse<IReadOnlyList<TenantResponse>>> GetAllAsync()
    {
        var tenants = await _unitOfWork.Tenants.GetAllAsync();
        _logger.LogInformation("Tenant List Retrieved. Count: {Count}", tenants.Count);

        var response = _mapper.Map<IReadOnlyList<TenantResponse>>(tenants);
        return ApiResponse<IReadOnlyList<TenantResponse>>.SuccessResponse(response, "Tenants retrieved successfully.");
    }

    public async Task<ApiResponse<TenantResponse>> CreateAsync(CreateTenantRequest request)
    {
        // 1. Business Rule: Duplicate name validation
        var exists = await _unitOfWork.Tenants.ExistsByNameAsync(request.Name);
        if (exists)
        {
            _logger.LogWarning("Create tenant failed. Duplicate name: '{Name}'", request.Name);
            return ApiResponse<TenantResponse>.FailureResponse(
                new List<string> { $"A tenant with the name '{request.Name}' already exists." },
                "Duplicate name conflict."
            );
        }

        // 2. Map & Add
        var tenant = _mapper.Map<Tenant>(request);
        await _unitOfWork.Tenants.AddAsync(tenant);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Tenant Created with ID {Id}, Name: {Name}", tenant.Id, tenant.Name);

        var response = _mapper.Map<TenantResponse>(tenant);
        return ApiResponse<TenantResponse>.SuccessResponse(response, "Tenant created successfully.");
    }

    public async Task<ApiResponse<TenantResponse>> UpdateAsync(Guid id, UpdateTenantRequest request)
    {
        // 1. Verify existence
        var tenant = await _unitOfWork.Tenants.GetByIdAsync(id);
        if (tenant == null)
        {
            _logger.LogWarning("Update tenant failed. Tenant with ID {Id} not found.", id);
            return ApiResponse<TenantResponse>.FailureResponse(
                new List<string> { $"Tenant with ID {id} was not found." },
                "Tenant not found."
            );
        }

        // 2. Duplicate name validation
        var exists = await _unitOfWork.Tenants.ExistsByNameAsync(request.Name, id);
        if (exists)
        {
            _logger.LogWarning("Update tenant failed. Duplicate name conflict: '{Name}'", request.Name);
            return ApiResponse<TenantResponse>.FailureResponse(
                new List<string> { $"Another tenant with the name '{request.Name}' already exists." },
                "Duplicate name conflict."
            );
        }

        // 3. Map values
        _mapper.Map(request, tenant);
        
        // Ensure ID stays the same
        tenant.Id = id;

        _unitOfWork.Tenants.Update(tenant);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Tenant Updated with ID {Id}, Name: {Name}", tenant.Id, tenant.Name);

        var response = _mapper.Map<TenantResponse>(tenant);
        return ApiResponse<TenantResponse>.SuccessResponse(response, "Tenant updated successfully.");
    }

    public async Task<ApiResponse<bool>> DeleteAsync(Guid id)
    {
        // 1. Verify existence
        var tenant = await _unitOfWork.Tenants.GetByIdAsync(id);
        if (tenant == null)
        {
            _logger.LogWarning("Delete tenant failed. Tenant with ID {Id} not found.", id);
            return ApiResponse<bool>.FailureResponse(
                new List<string> { $"Tenant with ID {id} was not found." },
                "Tenant not found."
            );
        }

        // 2. Delete (soft-delete under the hood)
        _unitOfWork.Tenants.Delete(tenant);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Tenant Deleted with ID {Id}", id);
        return ApiResponse<bool>.SuccessResponse(true, "Tenant deleted successfully.");
    }
}
