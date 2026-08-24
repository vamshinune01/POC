using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.BotCredential;

namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Manages the lifecycle of bot credentials used to authenticate /api/bot requests.
/// </summary>
public interface IBotCredentialService
{
    /// <summary>
    /// Creates a new credential bound to a single tenant. The raw key is returned once, in this
    /// response only - only its hash is persisted.
    /// </summary>
    Task<ApiResponse<CreateBotCredentialResponse>> CreateTenantCredentialAsync(Guid tenantId, CreateBotCredentialRequest request);

    /// <summary>
    /// Creates a shared, multi-tenant gateway credential (e.g. a voice/IVR platform) whose tenant
    /// is resolved per-request rather than by the credential itself. Platform-admin only.
    /// </summary>
    Task<ApiResponse<CreateBotCredentialResponse>> CreateSharedGatewayCredentialAsync(CreateBotCredentialRequest request);

    /// <summary>
    /// Lists a tenant's own credentials. Never includes raw keys or hashes.
    /// </summary>
    Task<ApiResponse<IReadOnlyList<BotCredentialDto>>> ListTenantCredentialsAsync(Guid tenantId);

    /// <summary>
    /// Revokes a credential belonging to the given tenant.
    /// </summary>
    Task<BaseResponse> RevokeTenantCredentialAsync(Guid tenantId, Guid credentialId);
}
