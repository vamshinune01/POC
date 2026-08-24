using Modules.Restaurant.Application.Interfaces;

namespace Modules.Restaurant.Api.BackgroundServices;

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
            using var scope = _scopeFactory.CreateScope();
            var cleanupService = scope.ServiceProvider.GetRequiredService<IDataCleanupService>();

            await RunSafelyAsync("purge expired OTP codes", () => cleanupService.PurgeExpiredOtpCodesAsync(stoppingToken));
            await RunSafelyAsync("deactivate stale bot sessions", () => cleanupService.DeactivateStaleBotSessionsAsync(stoppingToken));
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>
    /// Runs one cleanup operation independently, so a failure in one does not obscure whether the
    /// other succeeded.
    /// </summary>
    private async Task RunSafelyAsync(string operationName, Func<Task<int>> operation)
    {
        try
        {
            var affected = await operation();
            _logger.LogInformation("Cleanup job '{Operation}' affected {Count} rows.", operationName, affected);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Cleanup job '{Operation}' failed.", operationName);
        }
    }
}
