using RestaurantBotPOC.Application.Interfaces;

namespace RestaurantBotPOC.Api.BackgroundServices;

/// <summary>
/// Runs periodic data-hygiene cleanup (Phase 4 Step 6.7) - resolves IDataCleanupService via a fresh
/// scope each tick since this service is registered as a hosted singleton. Runs once immediately on
/// startup, then hourly.
/// </summary>
public class DataCleanupBackgroundService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DataCleanupBackgroundService> _logger;

    public DataCleanupBackgroundService(IServiceScopeFactory scopeFactory, ILogger<DataCleanupBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var cleanupService = scope.ServiceProvider.GetRequiredService<IDataCleanupService>();
                var purged = await cleanupService.PurgeExpiredOtpCodesAsync(stoppingToken);
                var deactivated = await cleanupService.DeactivateStaleBotSessionsAsync(stoppingToken);
                _logger.LogInformation(
                    "Cleanup run: purged {Purged} expired OTPs, deactivated {Deactivated} stale bot sessions.",
                    purged, deactivated);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Cleanup job run failed.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
