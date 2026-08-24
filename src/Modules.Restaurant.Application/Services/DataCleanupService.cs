using Modules.Restaurant.Application.Interfaces;
using Modules.Restaurant.Domain.Interfaces;

namespace Modules.Restaurant.Application.Services;

/// <summary>
/// Implements <see cref="IDataCleanupService"/>. Both operations bypass the tenant isolation filter
/// deliberately (Phase 4 Step 6.7) - a cleanup job has no HTTP request/tenant context and must reach
/// every tenant's stale data. Both are also bounded to MaxRowsPerRun per call, so a large backlog
/// (e.g. after the job was down for a while) cannot trigger one unbounded delete or in-memory load.
/// </summary>
public class DataCleanupService : IDataCleanupService
{
    private static readonly TimeSpan OtpPurgeGracePeriod = TimeSpan.FromHours(24);
    private static readonly TimeSpan BotSessionStaleThreshold = TimeSpan.FromHours(24);
    private const int MaxRowsPerRun = 500;

    private readonly IRestaurantUnitOfWork _unitOfWork;

    public DataCleanupService(IRestaurantUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<int> PurgeExpiredOtpCodesAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow - OtpPurgeGracePeriod;
        return await _unitOfWork.CustomerOtps.PurgeExpiredAsync(cutoff, MaxRowsPerRun, cancellationToken);
    }

    public async Task<int> DeactivateStaleBotSessionsAsync(CancellationToken cancellationToken = default)
    {
        var cutoff = DateTime.UtcNow - BotSessionStaleThreshold;
        var staleSessions = await _unitOfWork.BotSessions.FindStaleActiveSessionsAsync(cutoff, MaxRowsPerRun, cancellationToken);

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
