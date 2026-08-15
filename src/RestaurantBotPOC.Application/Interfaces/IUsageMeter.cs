namespace RestaurantBotPOC.Application.Interfaces;

/// <summary>
/// Records platform usage facts for metering (Phase 3 Step 5.1). Does not decide pricing -
/// billing consumes these records separately.
/// </summary>
public interface IUsageMeter
{
    /// <summary>
    /// Records a single usage event.
    /// </summary>
    Task RecordAsync(
        Guid tenantId,
        string metricType,
        decimal quantity,
        string correlationId,
        string? metadataJson = null,
        CancellationToken cancellationToken = default);
}
