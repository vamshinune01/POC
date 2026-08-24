using Modules.Restaurant.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Domain.Interfaces;

/// <summary>
/// Defines database queries specific to CustomerOtp entities.
/// </summary>
public interface ICustomerOtpRepository : IGenericRepository<CustomerOtp>
{
    /// <summary>
    /// Physically deletes up to maxRowsPerRun CustomerOtp rows that expired before expiredBefore,
    /// across every tenant (a genuine hard delete via EF Core's ExecuteDelete, bypassing both the
    /// tenant isolation filter and the soft-delete rewrite SaveChangesAsync normally applies).
    /// Bounded so a large backlog cannot trigger one unbounded table-wide DELETE. Reserved for the
    /// data-cleanup background job, which has no per-request tenant context.
    /// </summary>
    Task<int> PurgeExpiredAsync(DateTime expiredBefore, int maxRowsPerRun, CancellationToken cancellationToken = default);
}
