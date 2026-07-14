using Microsoft.EntityFrameworkCore.Storage;
using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Domain.Interfaces;
using RestaurantBotPOC.Persistence.Context;

namespace RestaurantBotPOC.Persistence.Repositories;

/// <summary>
/// Coordinates EF DbContext actions, transactions, and repository lifetimes.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly RestaurantBotPOCDbContext _context;
    private IDbContextTransaction? _transaction;
    private IUserRepository? _users;
    private IGenericRepository<Role>? _roles;
    private IRestaurantRepository? _restaurants;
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
    private IGenericRepository<RestaurantPhoneMapping>? _restaurantPhoneMappings;

    public UnitOfWork(RestaurantBotPOCDbContext context)
    {
        _context = context;
    }

    public IUserRepository Users => _users ??= new UserRepository(_context);

    public IGenericRepository<Role> Roles => _roles ??= new GenericRepository<Role>(_context);

    public IRestaurantRepository Restaurants => _restaurants ??= new RestaurantRepository(_context);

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

    public IGenericRepository<RestaurantPhoneMapping> RestaurantPhoneMappings => _restaurantPhoneMappings ??= new GenericRepository<RestaurantPhoneMapping>(_context);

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
