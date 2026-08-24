using Microsoft.EntityFrameworkCore.Storage;
using Modules.Restaurant.Domain.Entities;
using RestaurantBotPOC.Platform.Core.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Platform.Core.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Coordinates EF DbContext actions, transactions, and repository lifetimes for both Platform
/// and Restaurant repositories. One instance, two interface views - <see cref="IPlatformUnitOfWork"/>
/// and <see cref="IRestaurantUnitOfWork"/> - registered against the same instance per scope, so
/// change-tracking and SaveChanges stay unified even though callers depend on the narrower
/// interface matching what they actually own.
/// </summary>
public class UnitOfWork : IPlatformUnitOfWork, IRestaurantUnitOfWork
{
    private readonly RestaurantBotPOCDbContext _context;
    private IDbContextTransaction? _transaction;
    private IUserRepository? _users;
    private IGenericRepository<Role>? _roles;
    private IGenericRepository<TenantMembership>? _tenantMemberships;
    private ITenantRepository? _tenants;
    private IMenuCategoryRepository? _menuCategories;
    private IMenuItemRepository? _menuItems;
    private IAddOnRepository? _addOns;
    private ISpiceLevelRepository? _spiceLevels;
    private ICustomerRepository? _customers;
    private ICartRepository? _carts;
    private ICartItemRepository? _cartItems;
    private IOrderRepository? _orders;
    private IOrderItemRepository? _orderItems;
    private IPaymentRepository? _payments;
    private IBotSessionRepository? _botSessions;
    private IGenericRepository<TenantPhoneMapping>? _restaurantPhoneMappings;
    private ICustomerOtpRepository? _customerOtps;
    private IGenericRepository<CustomerIssue>? _customerIssues;
    private IGenericRepository<TenantBotCredential>? _tenantBotCredentials;
    private IGenericRepository<UsageEvent>? _usageEvents;
    private IGenericRepository<PricingPlan>? _pricingPlans;
    private IGenericRepository<PricingPlanRate>? _pricingPlanRates;
    private IGenericRepository<BillingPeriod>? _billingPeriods;
    private IGenericRepository<Invoice>? _invoices;
    private IGenericRepository<InvoiceLine>? _invoiceLines;
    private IGenericRepository<Adjustment>? _adjustments;
    private IGenericRepository<WorkflowDefinition>? _workflowDefinitions;
    private IGenericRepository<WorkflowExecution>? _workflowExecutions;
    private IGenericRepository<AuditEvent>? _auditEvents;
    private IGenericRepository<Integration>? _integrations;
    private IGenericRepository<WebhookEvent>? _webhookEvents;
    private IGenericRepository<RestaurantTenantSettings>? _restaurantTenantSettings;

    public UnitOfWork(RestaurantBotPOCDbContext context)
    {
        _context = context;
    }

    public IUserRepository Users => _users ??= new UserRepository(_context);

    public IGenericRepository<Role> Roles => _roles ??= new GenericRepository<Role>(_context);

    public IGenericRepository<TenantMembership> TenantMemberships => _tenantMemberships ??= new GenericRepository<TenantMembership>(_context);

    public ITenantRepository Tenants => _tenants ??= new TenantRepository(_context);

    public IMenuCategoryRepository MenuCategories => _menuCategories ??= new MenuCategoryRepository(_context);

    public IMenuItemRepository MenuItems => _menuItems ??= new MenuItemRepository(_context);

    public IAddOnRepository AddOns => _addOns ??= new AddOnRepository(_context);

    public ISpiceLevelRepository SpiceLevels => _spiceLevels ??= new SpiceLevelRepository(_context);

    public ICustomerRepository Customers => _customers ??= new CustomerRepository(_context);

    public ICartRepository Carts => _carts ??= new CartRepository(_context);

    public ICartItemRepository CartItems => _cartItems ??= new CartItemRepository(_context);

    public IOrderRepository Orders => _orders ??= new OrderRepository(_context);

    public IOrderItemRepository OrderItems => _orderItems ??= new OrderItemRepository(_context);

    public IPaymentRepository Payments => _payments ??= new PaymentRepository(_context);

    public IBotSessionRepository BotSessions => _botSessions ??= new BotSessionRepository(_context);

    public IGenericRepository<TenantPhoneMapping> TenantPhoneMappings => _restaurantPhoneMappings ??= new GenericRepository<TenantPhoneMapping>(_context);

    public ICustomerOtpRepository CustomerOtps => _customerOtps ??= new CustomerOtpRepository(_context);

    public IGenericRepository<CustomerIssue> CustomerIssues => _customerIssues ??= new GenericRepository<CustomerIssue>(_context);

    public IGenericRepository<TenantBotCredential> TenantBotCredentials => _tenantBotCredentials ??= new GenericRepository<TenantBotCredential>(_context);

    public IGenericRepository<UsageEvent> UsageEvents => _usageEvents ??= new GenericRepository<UsageEvent>(_context);

    public IGenericRepository<PricingPlan> PricingPlans => _pricingPlans ??= new GenericRepository<PricingPlan>(_context);

    public IGenericRepository<PricingPlanRate> PricingPlanRates => _pricingPlanRates ??= new GenericRepository<PricingPlanRate>(_context);

    public IGenericRepository<BillingPeriod> BillingPeriods => _billingPeriods ??= new GenericRepository<BillingPeriod>(_context);

    public IGenericRepository<Invoice> Invoices => _invoices ??= new GenericRepository<Invoice>(_context);

    public IGenericRepository<InvoiceLine> InvoiceLines => _invoiceLines ??= new GenericRepository<InvoiceLine>(_context);

    public IGenericRepository<Adjustment> Adjustments => _adjustments ??= new GenericRepository<Adjustment>(_context);

    public IGenericRepository<WorkflowDefinition> WorkflowDefinitions => _workflowDefinitions ??= new GenericRepository<WorkflowDefinition>(_context);

    public IGenericRepository<WorkflowExecution> WorkflowExecutions => _workflowExecutions ??= new GenericRepository<WorkflowExecution>(_context);

    public IGenericRepository<AuditEvent> AuditEvents => _auditEvents ??= new GenericRepository<AuditEvent>(_context);

    public IGenericRepository<Integration> Integrations => _integrations ??= new GenericRepository<Integration>(_context);

    public IGenericRepository<WebhookEvent> WebhookEvents => _webhookEvents ??= new GenericRepository<WebhookEvent>(_context);

    public IGenericRepository<RestaurantTenantSettings> RestaurantTenantSettings => _restaurantTenantSettings ??= new GenericRepository<RestaurantTenantSettings>(_context);

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        _transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
    }

    public async Task CommitTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction == null)
        {
            throw new InvalidOperationException("No active transaction found to commit.");
        }

        await _transaction.CommitAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public async Task RollbackTransactionAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction == null)
        {
            throw new InvalidOperationException("No active transaction found to roll back.");
        }

        await _transaction.RollbackAsync(cancellationToken);
        await _transaction.DisposeAsync();
        _transaction = null;
    }

    public void Dispose()
    {
        _transaction?.Dispose();
        _context.Dispose();
        GC.SuppressFinalize(this);
    }
}
