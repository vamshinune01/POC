namespace Modules.Restaurant.Application.Interfaces;

/// <summary>
/// Periodic data-hygiene operations (Phase 4 Step 6.7 cleanup jobs) - transient/operational data
/// only, not business/financial records. Runs across every tenant, no tenant context assumed.
/// </summary>
public interface IDataCleanupService
{
    /// <summary>
    /// Physically deletes CustomerOtp rows that expired well in the past. Returns the number of rows deleted.
    /// </summary>
    Task<int> PurgeExpiredOtpCodesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Flips IsActive to false on BotSession rows with no recent activity. Returns the number of sessions deactivated.
    /// </summary>
    Task<int> DeactivateStaleBotSessionsAsync(CancellationToken cancellationToken = default);
}
