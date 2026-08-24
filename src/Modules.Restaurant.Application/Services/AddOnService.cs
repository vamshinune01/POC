using AutoMapper;
using Microsoft.Extensions.Logging;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Menu;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Application.Services;

/// <summary>
/// Implements business services for managing menu add-ons.
/// </summary>
public class AddOnService : IAddOnService
{
    private readonly IRestaurantUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<AddOnService> _logger;
    private readonly ITenantContext _tenantContext;

    public AddOnService(
        IRestaurantUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<AddOnService> logger,
        ITenantContext tenantContext)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
        _tenantContext = tenantContext;
    }

    public async Task<ApiResponse<AddOnDto>> GetByIdAsync(Guid id)
    {
        var addOn = await _unitOfWork.AddOns.GetByIdAsync(id);
        if (addOn == null)
        {
            _logger.LogWarning("Add-on with ID {Id} was not found.", id);
            return ApiResponse<AddOnDto>.FailureResponse(
                new List<string> { $"Add-on with ID {id} was not found." },
                "Add-on not found."
            );
        }

        var response = _mapper.Map<AddOnDto>(addOn);
        return ApiResponse<AddOnDto>.SuccessResponse(response, "Add-on retrieved successfully.");
    }

    public async Task<ApiResponse<IReadOnlyList<AddOnDto>>> GetAllAsync(Guid tenantId)
    {
        var addOns = await _unitOfWork.AddOns.FindAsync(a => a.TenantId == tenantId);
        var response = _mapper.Map<IReadOnlyList<AddOnDto>>(addOns);
        return ApiResponse<IReadOnlyList<AddOnDto>>.SuccessResponse(response, "Add-ons retrieved successfully.");
    }

    public async Task<ApiResponse<AddOnDto>> CreateAsync(CreateAddOnRequest request)
    {
        // TenantId comes from the already-validated ambient context (AuthorizeTenantAttribute),
        // never trusted from the request body directly.
        var addOn = _mapper.Map<AddOn>(request);
        addOn.TenantId = _tenantContext.TenantId!.Value;
        await _unitOfWork.AddOns.AddAsync(addOn);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("AddOn Created: ID {Id}, Name: {Name}", addOn.Id, addOn.Name);

        var response = _mapper.Map<AddOnDto>(addOn);
        return ApiResponse<AddOnDto>.SuccessResponse(response, "Add-on created successfully.");
    }

    public async Task<ApiResponse<AddOnDto>> UpdateAsync(Guid id, UpdateAddOnRequest request)
    {
        var addOn = await _unitOfWork.AddOns.GetByIdAsync(id);
        if (addOn == null)
        {
            _logger.LogWarning("Update add-on failed. Add-on with ID {Id} not found.", id);
            return ApiResponse<AddOnDto>.FailureResponse(
                new List<string> { $"Add-on with ID {id} was not found." },
                "Add-on not found."
            );
        }

        _mapper.Map(request, addOn);
        addOn.Id = id;

        _unitOfWork.AddOns.Update(addOn);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("AddOn Updated: ID {Id}, Name: {Name}", addOn.Id, addOn.Name);

        var response = _mapper.Map<AddOnDto>(addOn);
        return ApiResponse<AddOnDto>.SuccessResponse(response, "Add-on updated successfully.");
    }

    public async Task<ApiResponse<bool>> DeleteAsync(Guid id)
    {
        var addOn = await _unitOfWork.AddOns.GetByIdAsync(id);
        if (addOn == null)
        {
            _logger.LogWarning("Delete add-on failed. Add-on with ID {Id} not found.", id);
            return ApiResponse<bool>.FailureResponse(
                new List<string> { $"Add-on with ID {id} was not found." },
                "Add-on not found."
            );
        }

        // Business Rule: Cannot delete add-on if referenced
        var isReferenced = await _unitOfWork.AddOns.IsReferencedAsync(id);
        if (isReferenced)
        {
            _logger.LogWarning("Delete add-on failed. Add-on {Id} is referenced by menu items.", id);
            return ApiResponse<bool>.FailureResponse(
                new List<string> { "Cannot delete add-on because it is referenced by one or more menu items." },
                "Cannot delete referenced add-on."
            );
        }

        _unitOfWork.AddOns.Delete(addOn);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("AddOn Deleted: ID {Id}", id);
        return ApiResponse<bool>.SuccessResponse(true, "Add-on deleted successfully.");
    }
}
