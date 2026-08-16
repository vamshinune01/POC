using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Domain.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements <see cref="IDataCleanupService"/>. Both operations bypass the tenant isolation filter
/// deliberately (Phase 4 Step 6.7) - a cleanup job has no HTTP request/tenant context and must reach
/// every tenant's stale data, the same "legitimately cross-tenant" situation TenantService already
/// solves via FindIgnoringTenantScopeAsync.
/// </summary>
public class DataCleanupService : IDataCleanupService
{
    private static readonly TimeSpan OtpPurgeGracePeriod = TimeSpan.FromHours(24);
    private static readonly TimeSpan BotSessionStaleThreshold = TimeSpan.FromHours(24);

    private readonly IRestaurantUnitOfWork _unitOfWork;

    public DataCleanupService(IRestaurantUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<int> PurgeExpiredOtpCodesAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow - OtpPurgeGracePeriod;
        return await _unitOfWork.CustomerOtps.ExecuteDeleteIgnoringTenantScopeAsync(o => o.ExpiresAt < cutoff, cancellationToken);
    }

    public async Task<int> DeactivateStaleBotSessionsAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow - BotSessionStaleThreshold;
        var staleSessions = await _unitOfWork.BotSessions.FindIgnoringTenantScopeAsync(
            s => s.IsActive && !s.IsDeleted && s.LastActivityDate < cutoff);

        foreach (var session in staleSessions)
        {
            session.IsActive = false;
            _unitOfWork.BotSessions.Update(session);
        }

        if (staleSessions.Count > 0)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return staleSessions.Count;
    }
}
