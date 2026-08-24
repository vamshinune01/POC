using System.Linq;
using AutoMapper;
using Microsoft.Extensions.Logging;
using Modules.Restaurant.Application.Events;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Order;
using RestaurantBotPOC.Contracts.Platform;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Enums;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Application.Services;

/// <summary>
/// Service implementing customer checkouts and order state machine rules.
/// </summary>
public class OrderService : IOrderService
{
    private readonly IRestaurantUnitOfWork _unitOfWork;
    private readonly ITenantRepository _tenantRepository;
    private readonly IPlatformPaymentService _platformPaymentService;
    private readonly IMapper _mapper;
    private readonly IDomainEventDispatcher _domainEventDispatcher;
    private readonly ILogger<OrderService> _logger;
    private readonly ITenantContext _tenantContext;
    private readonly IOtpService _otpService;

    public OrderService(
        IRestaurantUnitOfWork unitOfWork,
        ITenantRepository tenantRepository,
        IPlatformPaymentService platformPaymentService,
        IMapper mapper,
        IDomainEventDispatcher domainEventDispatcher,
        ILogger<OrderService> logger,
        ITenantContext tenantContext,
        IOtpService otpService)
    {
        _unitOfWork = unitOfWork;
        _tenantRepository = tenantRepository;
        _platformPaymentService = platformPaymentService;
        _mapper = mapper;
        _domainEventDispatcher = domainEventDispatcher;
        _logger = logger;
        _tenantContext = tenantContext;
        _otpService = otpService;
    }

    /// <summary>
    /// Ensures tenant context is established before any tenant-scoped query runs. Anonymous
    /// customer-facing callers (OrderController) have no context set yet, so this resolves it
    /// from the customer's own record, bypassing the tenant filter since the tenant isn't known
    /// yet.
    /// </summary>
    private async Task<bool> EnsureTenantContextFromCustomerAsync(Guid restaurantCustomerId)
    {
        if (_tenantContext.TenantId.HasValue)
        {
            return true;
        }

        var customers = await _unitOfWork.Customers.FindIgnoringTenantScopeAsync(
            c => c.Id == restaurantCustomerId && !c.IsDeleted);
        var customer = customers.FirstOrDefault();
        if (customer == null)
        {
            return false;
        }

        _tenantContext.SetTenantId(customer.TenantId);
        return true;
    }

    public async Task<ApiResponse<OrderResponse>> CheckoutAsync(CheckoutRequest request)
    {
        _logger.LogInformation("Checkout Started for RestaurantCustomer {RestaurantCustomerId}", request.RestaurantCustomerId);

        if (!await EnsureTenantContextFromCustomerAsync(request.RestaurantCustomerId))
        {
            return ApiResponse<OrderResponse>.FailureResponse(
                new List<string> { "RestaurantCustomer profile not found." });
        }

        // 1. Fetch RestaurantCustomer
        var customer = await _unitOfWork.Customers.GetByIdAsync(request.RestaurantCustomerId);
        if (customer == null || customer.IsDeleted)
        {
            return ApiResponse<OrderResponse>.FailureResponse(
                new List<string> { "RestaurantCustomer profile not found." });
        }

        // 2. Fetch Active Cart with items and restaurant settings
        var cart = await _unitOfWork.Carts.GetByCustomerIdWithDetailsAsync(request.RestaurantCustomerId);
        if (cart == null || cart.IsDeleted || !cart.CartItems.Any(ci => !ci.IsDeleted))
        {
            return ApiResponse<OrderResponse>.FailureResponse(
                new List<string> { "RestaurantCustomer's shopping cart is empty or does not exist." });
        }

        // Fetch Tenant details for Tax calculation
        var restaurant = await _tenantRepository.GetByIdAsync(cart.TenantId);
        if (restaurant == null || restaurant.IsDeleted)
        {
            return ApiResponse<OrderResponse>.FailureResponse(
                new List<string> { "Associated restaurant is missing or inactive." });
        }

        var settings = (await _unitOfWork.RestaurantTenantSettings.FindAsync(s => s.TenantId == cart.TenantId)).FirstOrDefault();
        if (settings == null)
        {
            return ApiResponse<OrderResponse>.FailureResponse(
                new List<string> { "Associated restaurant is missing or inactive." });
        }

        // OTP Gate verification check
        if (!await _otpService.IsPhoneVerifiedAsync(customer.PhoneNumber, cart.TenantId))
        {
            _logger.LogWarning("Checkout blocked — Phone number {Phone} is not verified via OTP for Tenant {TenantId}.", 
                customer.PhoneNumber, cart.TenantId);
            return ApiResponse<OrderResponse>.FailureResponse(
                new List<string> { "Mobile number must be verified via OTP before checking out." });
        }

        // 3. Guard: Tenant must be open to accept new orders
        if (!settings.IsOpen)
        {
            var closedMsg = string.IsNullOrWhiteSpace(settings.ClosedMessage)
                ? "The restaurant is currently closed and not accepting new orders."
                : $"Tenant is currently closed: {settings.ClosedMessage}";
            _logger.LogWarning(
                "Checkout blocked — Tenant {TenantId} is closed. RestaurantCustomer {RestaurantCustomerId}",
                cart.TenantId, request.RestaurantCustomerId);
            return ApiResponse<OrderResponse>.FailureResponse(new List<string> { closedMsg });
        }

        // 3. Verify Menu Items are available
        decimal subtotal = 0;
        decimal addOnsTotal = 0;
        var orderItems = new List<OrderItem>();

        foreach (var cartItem in cart.CartItems.Where(ci => !ci.IsDeleted))
        {
            // Eager load MenuItem with its configurations to verify validity
            var menuItemsResult = await _unitOfWork.MenuItems.GetPagedAsync(
                1, 1, m => m.Id == cartItem.MenuItemId, null, "MenuItemSpiceLevels,MenuItemAddOns");
            var menuItem = menuItemsResult.Items.FirstOrDefault();

            if (menuItem == null || menuItem.IsDeleted || !menuItem.IsAvailable)
            {
                return ApiResponse<OrderResponse>.FailureResponse(
                    new List<string> { $"The menu item '{cartItem.MenuItem?.Name ?? "Unknown"}' is no longer available." });
            }

            // Verify Spice Level matches allowed configurations
            string? spiceLevelName = null;
            if (cartItem.SpiceLevelId.HasValue)
            {
                var allowedSpice = menuItem.MenuItemSpiceLevels
                    .FirstOrDefault(ms => ms.SpiceLevelId == cartItem.SpiceLevelId.Value);
                if (allowedSpice == null)
                {
                    return ApiResponse<OrderResponse>.FailureResponse(
                        new List<string> { $"Spice level is not configured for item '{menuItem.Name}'." });
                }

                var spiceDetails = await _unitOfWork.SpiceLevels.GetByIdAsync(cartItem.SpiceLevelId.Value);
                spiceLevelName = spiceDetails?.Name;
            }

            // Create OrderItem snapshot
            var orderItem = new OrderItem
            {
                MenuItemId = menuItem.Id,
                ItemName = menuItem.Name,
                Quantity = cartItem.Quantity,
                UnitPrice = menuItem.Price,
                SpiceLevelName = spiceLevelName,
                SpecialInstructions = cartItem.SpecialInstructions,
                CreatedDate = DateTime.UtcNow
            };

            subtotal += menuItem.Price * cartItem.Quantity;

            // Verify and copy Add-ons snapshots
            foreach (var cartAddOn in cartItem.CartItemAddOns)
            {
                var allowedAddOn = menuItem.MenuItemAddOns
                    .FirstOrDefault(ma => ma.AddOnId == cartAddOn.AddOnId);
                if (allowedAddOn == null)
                {
                    return ApiResponse<OrderResponse>.FailureResponse(
                        new List<string> { $"Add-on is not configured for item '{menuItem.Name}'." });
                }

                var addOnDetails = await _unitOfWork.AddOns.GetByIdAsync(cartAddOn.AddOnId);
                if (addOnDetails == null || addOnDetails.IsDeleted)
                {
                    return ApiResponse<OrderResponse>.FailureResponse(
                        new List<string> { $"Add-on '{cartAddOn.AddOnId}' no longer exists." });
                }

                var orderAddOn = new OrderItemAddOn
                {
                    AddOnName = addOnDetails.Name,
                    Price = addOnDetails.Price,
                    CreatedDate = DateTime.UtcNow
                };

                orderItem.OrderItemAddOns.Add(orderAddOn);
                addOnsTotal += addOnDetails.Price * cartItem.Quantity;
            }

            orderItems.Add(orderItem);
        }

        // Calculate tax based on restaurant settings
        decimal taxRate = settings.TaxPercentage / 100.0m;
        decimal taxAmount = Math.Round((subtotal + addOnsTotal) * taxRate, 2);
        decimal totalAmount = subtotal + addOnsTotal + taxAmount;

        // 4. Generate unique order number
        var todayStr = DateTime.UtcNow.ToString("yyyyMMdd");
        var today = DateTime.UtcNow.Date;
        var (_, totalOrdersToday) = await _unitOfWork.Orders.GetPagedAsync(
            1, 1, o => o.CreatedDate >= today);
        var orderNumber = $"ORD-{todayStr}-{(totalOrdersToday + 1):D4}";

        // Validate parsed payment method
        if (!Enum.TryParse<PaymentMethod>(request.PaymentMethod, true, out var paymentMethodEnum))
        {
            return ApiResponse<OrderResponse>.FailureResponse(
                new List<string> { $"Invalid payment method '{request.PaymentMethod}'." });
        }

        // 5. Create Order record
        var order = new Order
        {
            OrderNumber = orderNumber,
            TenantId = cart.TenantId,
            RestaurantCustomerId = request.RestaurantCustomerId,
            Subtotal = subtotal,
            TaxAmount = taxAmount,
            TotalAmount = totalAmount,
            OrderStatus = OrderStatus.New,
            PaymentStatus = PaymentStatus.Pending,
            PaymentMethod = paymentMethodEnum,
            PickupTime = request.PickupTime,
            CustomerNotes = request.CustomerNotes,
            CreatedBy = "CustomerSystem",
            OrderItems = orderItems
        };

        // 8. Persist all changes atomically inside a transaction
        await _unitOfWork.BeginTransactionAsync();
        Payment payment;
        try
        {
            await _unitOfWork.Orders.AddAsync(order);

            // 6. Charge via the tenant's configured payment provider (falls back to the "Mock"
            // provider if the tenant hasn't configured a real one - see PlatformPaymentService).
            var chargeResult = await _platformPaymentService.ChargeAsync(
                cart.TenantId,
                totalAmount,
                restaurant.Currency,
                new Dictionary<string, string> { ["orderId"] = order.Id.ToString(), ["orderNumber"] = order.OrderNumber });

            if (!chargeResult.Succeeded)
            {
                await _unitOfWork.RollbackTransactionAsync();
                return ApiResponse<OrderResponse>.FailureResponse(
                    new List<string> { chargeResult.FailureReason ?? "Payment could not be processed." },
                    "Payment failed.");
            }

            payment = new Payment
            {
                OrderId = order.Id,
                TransactionId = chargeResult.ProviderReference,
                PaymentMethod = paymentMethodEnum,
                Amount = totalAmount,
                PaymentStatus = PaymentStatus.Completed,
                PaymentDate = DateTime.UtcNow,
                CreatedDate = DateTime.UtcNow
            };
            order.Payment = payment;
            order.PaymentStatus = PaymentStatus.Completed;

            // 7. Clear Shopping Cart (Soft delete)
            foreach (var item in cart.CartItems)
            {
                item.IsDeleted = true;
                item.ModifiedDate = DateTime.UtcNow;
                item.ModifiedBy = "CustomerSystem";
                _unitOfWork.CartItems.Update(item);
            }
            cart.IsDeleted = true;
            cart.ModifiedDate = DateTime.UtcNow;
            cart.ModifiedBy = "CustomerSystem";
            _unitOfWork.Carts.Update(cart);

            // Note: the OTP is deliberately NOT consumed/soft-deleted here anymore. The same
            // verified session (now valid for a 60-minute window, see OtpService.SessionValidityWindow)
            // is also what IsPhoneVerifiedAsync checks to authorize post-checkout actions like
            // viewing the resulting order or a repeat order within the same visit - consuming it
            // at checkout would break those for a customer still within their session window.

            await _unitOfWork.SaveChangesAsync();
            await _unitOfWork.CommitTransactionAsync();
        }
        catch (System.Exception ex)
        {
            _logger.LogError(ex, "Checkout transaction failed. Rolling back changes.");
            await _unitOfWork.RollbackTransactionAsync();
            throw;
        }

        _logger.LogInformation("Order Created: OrderId={OrderId}, OrderNumber={OrderNumber}, TotalAmount={TotalAmount}", 
            order.Id, order.OrderNumber, order.TotalAmount);
        _logger.LogInformation("Payment Created: TransactionId={TransactionId} for Order {OrderNumber}", 
            payment.TransactionId, order.OrderNumber);

        // Publish OrderCreated - Notification, Metering, and Audit each subscribe independently
        // (frozen architecture §21); checkout logic no longer knows about any of them directly.
        await _domainEventDispatcher.PublishAsync(new OrderCreatedEvent(
            OrderId: order.Id,
            OrderNumber: order.OrderNumber,
            TenantId: order.TenantId,
            RestaurantCustomerId: order.RestaurantCustomerId,
            TotalAmount: order.TotalAmount,
            CorrelationId: order.Id.ToString()));

        var response = new OrderResponse
        {
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            TotalAmount = order.TotalAmount,
            OrderStatus = order.OrderStatus.ToString(),
            PaymentStatus = order.PaymentStatus.ToString(),
            TransactionId = payment.TransactionId
        };

        return ApiResponse<OrderResponse>.SuccessResponse(response, "Checkout completed successfully.");
    }

    public async Task<ApiResponse<OrderDto>> GetOrderByIdAsync(Guid orderId)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            var matches = await _unitOfWork.Orders.FindIgnoringTenantScopeAsync(o => o.Id == orderId && !o.IsDeleted);
            var match = matches.FirstOrDefault();
            if (match == null)
            {
                return ApiResponse<OrderDto>.FailureResponse(new List<string> { "Order not found." });
            }

            _tenantContext.SetTenantId(match.TenantId);
        }

        var order = await _unitOfWork.Orders.GetWithDetailsAsync(orderId);
        if (order == null || order.IsDeleted)
        {
            return ApiResponse<OrderDto>.FailureResponse(
                new List<string> { "Order not found." });
        }

        // A GUID existing within the resolved tenant is not authorization by itself - confirm the
        // caller's current session is OTP-verified for this specific order's owning customer,
        // closing the IDOR gap where any caller who knows/guesses an orderId could view another
        // customer's order details.
        if (order.RestaurantCustomer == null || !await _otpService.IsPhoneVerifiedAsync(order.RestaurantCustomer.PhoneNumber, order.TenantId))
        {
            return ApiResponse<OrderDto>.FailureResponse(
                new List<string> { "Phone verification required. Please verify your phone number via OTP before accessing this resource." });
        }

        var dto = _mapper.Map<OrderDto>(order);
        return ApiResponse<OrderDto>.SuccessResponse(dto);
    }

    public async Task<ApiResponse<IReadOnlyList<OrderDto>>> GetCustomerOrdersAsync(Guid restaurantCustomerId)
    {
        if (!await EnsureTenantContextFromCustomerAsync(restaurantCustomerId))
        {
            return ApiResponse<IReadOnlyList<OrderDto>>.SuccessResponse(new List<OrderDto>());
        }

        var customer = await _unitOfWork.Customers.GetByIdAsync(restaurantCustomerId);
        if (customer == null || customer.IsDeleted || !await _otpService.IsPhoneVerifiedAsync(customer.PhoneNumber, customer.TenantId))
        {
            return ApiResponse<IReadOnlyList<OrderDto>>.SuccessResponse(new List<OrderDto>());
        }

        var orders = await _unitOfWork.Orders.GetCustomerOrdersAsync(restaurantCustomerId);
        var dtos = _mapper.Map<IReadOnlyList<OrderDto>>(orders);
        return ApiResponse<IReadOnlyList<OrderDto>>.SuccessResponse(dtos);
    }

    public async Task<ApiResponse<IReadOnlyList<OrderDto>>> GetPendingOrdersAsync(Guid tenantId)
    {
        var orders = await _unitOfWork.Orders.GetPendingOrdersAsync(tenantId);
        var dtos = _mapper.Map<IReadOnlyList<OrderDto>>(orders);
        return ApiResponse<IReadOnlyList<OrderDto>>.SuccessResponse(dtos);
    }

    public async Task<ApiResponse<OrderDto>> UpdateOrderStatusAsync(Guid orderId, string status)
    {
        // 1. Fetch Order
        var order = await _unitOfWork.Orders.GetWithDetailsAsync(orderId);
        if (order == null || order.IsDeleted)
        {
            return ApiResponse<OrderDto>.FailureResponse(
                new List<string> { "Order not found." });
        }

        // 2. Validate Status string parsed to enum
        if (!Enum.TryParse<OrderStatus>(status, true, out var newStatus))
        {
            return ApiResponse<OrderDto>.FailureResponse(
                new List<string> { $"Invalid order status value '{status}'." });
        }

        var oldStatus = order.OrderStatus;

        // 3. Enforce State Machine Transitions
        bool isValidTransition = false;
        switch (oldStatus)
        {
            case OrderStatus.New:
                isValidTransition = newStatus == OrderStatus.Accepted || newStatus == OrderStatus.Cancelled;
                break;
            case OrderStatus.Accepted:
                isValidTransition = newStatus == OrderStatus.Preparing || newStatus == OrderStatus.Cancelled;
                break;
            case OrderStatus.Preparing:
                isValidTransition = newStatus == OrderStatus.ReadyForPickup;
                break;
            case OrderStatus.ReadyForPickup:
                isValidTransition = newStatus == OrderStatus.Completed;
                break;
            case OrderStatus.Completed:
            case OrderStatus.Cancelled:
                isValidTransition = false; // Terminal states cannot transition further
                break;
        }

        if (!isValidTransition)
        {
            _logger.LogWarning("Invalid Order Status Transition Attempted: {OldStatus} -> {NewStatus} for Order {OrderId}", 
                oldStatus, newStatus, orderId);
            return ApiResponse<OrderDto>.FailureResponse(
                new List<string> { $"Transition from '{oldStatus}' to '{newStatus}' is not allowed." });
        }

        // Apply transition
        order.OrderStatus = newStatus;
        order.ModifiedDate = DateTime.UtcNow;
        order.ModifiedBy = "ManagementSystem";

        if (newStatus == OrderStatus.Cancelled)
        {
            _logger.LogInformation("Order Cancelled: OrderId={OrderId}, OrderNumber={OrderNumber}", 
                order.Id, order.OrderNumber);
        }
        else
        {
            _logger.LogInformation("Order Status Updated: OrderId={OrderId}, OrderNumber={OrderNumber}, Status={Status}", 
                order.Id, order.OrderNumber, newStatus);
        }

        await _unitOfWork.SaveChangesAsync();

        var dto = _mapper.Map<OrderDto>(order);
        return ApiResponse<OrderDto>.SuccessResponse(dto, $"Order status transitioned to '{newStatus}' successfully.");
    }
}
