using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Entities;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace RestaurantBotPOC.Domain.Interfaces;

/// <summary>
/// Orchestrates unit of work transactions and repository access.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    /// <summary>
    /// Gets the repository instance for Users.
    /// </summary>
    IUserRepository Users { get; }

    /// <summary>
    /// Gets the repository instance for Roles.
    /// </summary>
    IGenericRepository<Role> Roles { get; }

    /// <summary>
    /// Gets the repository instance for TenantMemberships.
    /// </summary>
    IGenericRepository<TenantMembership> TenantMemberships { get; }

    /// <summary>
    /// Gets the repository instance for Tenants (merged Tenants).
    /// </summary>
    ITenantRepository Tenants { get; }

    /// <summary>
    /// Gets the repository instance for MenuCategories.
    /// </summary>
    IMenuCategoryRepository MenuCategories { get; }

    /// <summary>
    /// Gets the repository instance for MenuItems.
    /// </summary>
    IMenuItemRepository MenuItems { get; }

    /// <summary>
    /// Gets the repository instance for AddOns.
    /// </summary>
    IAddOnRepository AddOns { get; }

    /// <summary>
    /// Gets the repository instance for SpiceLevels.
    /// </summary>
    ISpiceLevelRepository SpiceLevels { get; }

    /// <summary>
    /// Gets the repository instance for Customers.
    /// </summary>
    ICustomerRepository Customers { get; }

    /// <summary>
    /// Gets the repository instance for Carts.
    /// </summary>
    ICartRepository Carts { get; }

    /// <summary>
    /// Gets the repository instance for CartItems.
    /// </summary>
    ICartItemRepository CartItems { get; }

    /// <summary>
    /// Gets the repository instance for Orders.
    /// </summary>
    IOrderRepository Orders { get; }

    /// <summary>
    /// Gets the repository instance for OrderItems.
    /// </summary>
    IOrderItemRepository OrderItems { get; }

    /// <summary>
    /// Gets the repository instance for Payments.
    /// </summary>
    IPaymentRepository Payments { get; }

    /// <summary>
    /// Gets the repository instance for BotSessions.
    /// </summary>
    IBotSessionRepository BotSessions { get; }

    /// <summary>
    /// Gets the repository instance for TenantPhoneMappings.
    /// </summary>
    IGenericRepository<TenantPhoneMapping> TenantPhoneMappings { get; }

    /// <summary>
    /// Gets the repository instance for CustomerOtps.
    /// </summary>
    IGenericRepository<CustomerOtp> CustomerOtps { get; }

    /// <summary>
    /// Gets the repository instance for CustomerIssues.
    /// </summary>
    IGenericRepository<CustomerIssue> CustomerIssues { get; }

    /// <summary>
    /// Gets the repository instance for TenantBotCredentials.
    /// </summary>
    IGenericRepository<TenantBotCredential> TenantBotCredentials { get; }

    /// <summary>
    /// Commits all changes made in this unit of work to the database.
    /// </summary>
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts a database transaction.
    /// </summary>
    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Commits the current database transaction.
    /// </summary>
    Task CommitTransactionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Rolls back the current database transaction.
    /// </summary>
    Task RollbackTransactionAsync(CancellationToken cancellationToken = default);
}
