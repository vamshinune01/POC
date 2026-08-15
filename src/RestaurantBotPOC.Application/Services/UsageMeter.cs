using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements <see cref="IUsageMeter"/> as a direct, synchronous write to the UsageEvents table.
/// </summary>
public class UsageMeter : IUsageMeter
{
    private readonly IPlatformUnitOfWork _unitOfWork;

    public UsageMeter(IPlatformUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task RecordAsync(
        Guid tenantId,
        string metricType,
        decimal quantity,
        string correlationId,
        string? metadataJson = null,
        CancellationToken cancellationToken = default)
    {
        var usageEvent = new UsageEvent
        {
            TenantId = tenantId,
            MetricType = metricType,
            Quantity = quantity,
            Timestamp = DateTime.UtcNow,
            CorrelationId = correlationId,
            Metadata = metadataJson
        };

        await _unitOfWork.UsageEvents.AddAsync(usageEvent);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
