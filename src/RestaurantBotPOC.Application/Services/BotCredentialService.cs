using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.BotCredential;
using RestaurantBotPOC.Platform.Core.Common;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements bot credential lifecycle management.
/// </summary>
public class BotCredentialService : IBotCredentialService
{
    private readonly IPlatformUnitOfWork _unitOfWork;
    private readonly ILogger<BotCredentialService> _logger;

    public BotCredentialService(IPlatformUnitOfWork unitOfWork, ILogger<BotCredentialService> logger)
    {
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<ApiResponse<CreateBotCredentialResponse>> CreateTenantCredentialAsync(Guid tenantId, CreateBotCredentialRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Label))
        {
            return ApiResponse<CreateBotCredentialResponse>.FailureResponse(
                new List<string> { "Label is required." });
        }

        var tenant = await _unitOfWork.Tenants.GetByIdAsync(tenantId);
        if (tenant == null || tenant.IsDeleted)
        {
            return ApiResponse<CreateBotCredentialResponse>.FailureResponse(
                new List<string> { "Tenant not found." });
        }

        var rawKey = BotCredentialHasher.GenerateRawKey();
        var credential = new TenantBotCredential
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            KeyHash = BotCredentialHasher.ComputeHash(rawKey),
            Label = request.Label,
            Status = "Active",
            CreatedDate = DateTime.UtcNow,
            CreatedBy = "TenantOwner"
        };

        await _unitOfWork.TenantBotCredentials.AddAsync(credential);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Bot credential created: Id={Id}, TenantId={TenantId}, Label={Label}",
            credential.Id, tenantId, credential.Label);

        return ApiResponse<CreateBotCredentialResponse>.SuccessResponse(new CreateBotCredentialResponse
        {
            Id = credential.Id,
            Label = credential.Label,
            RawKey = rawKey
        }, "Bot credential created. Store this key now - it will not be shown again.");
    }

    public async Task<ApiResponse<CreateBotCredentialResponse>> CreateSharedGatewayCredentialAsync(CreateBotCredentialRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Label))
        {
            return ApiResponse<CreateBotCredentialResponse>.FailureResponse(
                new List<string> { "Label is required." });
        }

        var rawKey = BotCredentialHasher.GenerateRawKey();
        var credential = new TenantBotCredential
        {
            Id = Guid.NewGuid(),
            TenantId = null,
            KeyHash = BotCredentialHasher.ComputeHash(rawKey),
            Label = request.Label,
            Status = "Active",
            CreatedDate = DateTime.UtcNow,
            CreatedBy = "PlatformAdmin"
        };

        await _unitOfWork.TenantBotCredentials.AddAsync(credential);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Shared-gateway bot credential created: Id={Id}, Label={Label}",
            credential.Id, credential.Label);

        return ApiResponse<CreateBotCredentialResponse>.SuccessResponse(new CreateBotCredentialResponse
        {
            Id = credential.Id,
            Label = credential.Label,
            RawKey = rawKey
        }, "Shared-gateway bot credential created. Store this key now - it will not be shown again.");
    }

    public async Task<ApiResponse<IReadOnlyList<BotCredentialDto>>> ListTenantCredentialsAsync(Guid tenantId)
    {
        // TenantBotCredential.TenantId is nullable, so it's deliberately outside the automatic
        // tenant query filter - the explicit predicate here is what scopes this to the caller's
        // own tenant, not the global filter.
        var credentials = await _unitOfWork.TenantBotCredentials.FindAsync(c => c.TenantId == tenantId && !c.IsDeleted);

        var dtos = credentials
            .OrderByDescending(c => c.CreatedDate)
            .Select(c => new BotCredentialDto
            {
                Id = c.Id,
                TenantId = c.TenantId,
                Label = c.Label,
                Status = c.Status,
                CreatedDate = c.CreatedDate
            })
            .ToList();

        return ApiResponse<IReadOnlyList<BotCredentialDto>>.SuccessResponse(dtos);
    }

    public async Task<BaseResponse> RevokeTenantCredentialAsync(Guid tenantId, Guid credentialId)
    {
        var credential = await _unitOfWork.TenantBotCredentials.GetByIdAsync(credentialId);

        // Explicit ownership check is mandatory here: this table isn't tenant-filtered by the
        // global query filter (TenantId is nullable by design), so nothing else stops a caller
        // from revoking another tenant's credential by guessing its id.
        if (credential == null || credential.IsDeleted || credential.TenantId != tenantId)
        {
            return new BaseResponse { Success = false, Message = "Bot credential not found." };
        }

        credential.Status = "Revoked";
        credential.ModifiedDate = DateTime.UtcNow;
        credential.ModifiedBy = "TenantOwner";

        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Bot credential revoked: Id={Id}, TenantId={TenantId}", credentialId, tenantId);

        return new BaseResponse { Success = true, Message = "Bot credential revoked." };
    }
}
