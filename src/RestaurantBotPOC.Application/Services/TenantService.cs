using AutoMapper;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Tenant;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements business services for managing tenant profiles.
/// </summary>
public class TenantService : ITenantService
{
    private readonly IPlatformUnitOfWork _unitOfWork;
    private readonly IRestaurantUnitOfWork _restaurantUnitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<TenantService> _logger;

    public TenantService(
        IPlatformUnitOfWork unitOfWork,
        IRestaurantUnitOfWork restaurantUnitOfWork,
        IMapper mapper,
        ILogger<TenantService> logger)
    {
        _unitOfWork = unitOfWork;
        _restaurantUnitOfWork = restaurantUnitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    // Tenant management is a platform-admin capability that must see every tenant regardless of
    // the caller's own tenant context - that's why Tenant itself carries no TenantId column to
    // filter on. RestaurantTenantSettings does carry TenantId, so it's subject to the fail-closed
    // per-tenant query filter (RestaurantBotPOCDbContext.OnModelCreating) unless explicitly
    // bypassed here via FindIgnoringTenantScopeAsync - the same escape hatch bot-credential/
    // phone-routing code uses for the same "legitimately cross-tenant" reason.
    private async Task<RestaurantTenantSettings> GetSettingsAsync(Guid tenantId)
    {
        var results = await _restaurantUnitOfWork.RestaurantTenantSettings
            .FindIgnoringTenantScopeAsync(s => s.TenantId == tenantId && !s.IsDeleted);
        return results.First();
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

        var settings = await GetSettingsAsync(id);

        _logger.LogInformation("Tenant Retrieved with ID {Id}", id);
        var response = _mapper.Map<TenantResponse>(tenant);
        _mapper.Map(settings, response);
        return ApiResponse<TenantResponse>.SuccessResponse(response, "Tenant retrieved successfully.");
    }

    public async Task<ApiResponse<IReadOnlyList<TenantResponse>>> GetAllAsync()
    {
        var tenants = await _unitOfWork.Tenants.GetAllAsync();
        var allSettings = await _restaurantUnitOfWork.RestaurantTenantSettings
            .FindIgnoringTenantScopeAsync(s => !s.IsDeleted);
        var settingsByTenant = allSettings.ToDictionary(s => s.TenantId);

        _logger.LogInformation("Tenant List Retrieved. Count: {Count}", tenants.Count);

        var response = tenants.Select(tenant =>
        {
            var dto = _mapper.Map<TenantResponse>(tenant);
            _mapper.Map(settingsByTenant[tenant.Id], dto);
            return dto;
        }).ToList();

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

        // 2. Map & Add - Tenant and its RestaurantTenantSettings are created together, one row
        // each, so every tenant always has exactly one settings row from the moment it exists.
        var tenant = _mapper.Map<Tenant>(request);
        await _unitOfWork.Tenants.AddAsync(tenant);

        var settings = _mapper.Map<RestaurantTenantSettings>(request);
        settings.TenantId = tenant.Id;
        await _restaurantUnitOfWork.RestaurantTenantSettings.AddAsync(settings);

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Tenant Created with ID {Id}, Name: {Name}", tenant.Id, tenant.Name);

        var response = _mapper.Map<TenantResponse>(tenant);
        _mapper.Map(settings, response);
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

        var settings = await GetSettingsAsync(id);
        _mapper.Map(request, settings);
        _restaurantUnitOfWork.RestaurantTenantSettings.Update(settings);

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Tenant Updated with ID {Id}, Name: {Name}", tenant.Id, tenant.Name);

        var response = _mapper.Map<TenantResponse>(tenant);
        _mapper.Map(settings, response);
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
