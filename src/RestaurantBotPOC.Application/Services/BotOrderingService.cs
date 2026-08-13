using AutoMapper;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Bot;
using RestaurantBotPOC.Contracts.DTOs.Cart;
using RestaurantBotPOC.Contracts.DTOs.RestaurantCustomer;
using RestaurantBotPOC.Contracts.DTOs.Order;
using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Domain.Enums;
using RestaurantBotPOC.Domain.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements the AI bot ordering integration service, translating natural language configurations
/// and offering simplified payloads for chatbots and voice systems.
/// </summary>
public class BotOrderingService : IBotOrderingService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICustomerService _customerService;
    private readonly ICartService _cartService;
    private readonly IOrderService _orderService;
    private readonly IMapper _mapper;
    private readonly ITenantContext _tenantContext;
    private readonly ILogger<BotOrderingService> _logger;

    public BotOrderingService(
        IUnitOfWork unitOfWork,
        ICustomerService customerService,
        ICartService cartService,
        IOrderService orderService,
        IMapper mapper,
        ITenantContext tenantContext,
        ILogger<BotOrderingService> logger)
    {
        _unitOfWork = unitOfWork;
        _customerService = customerService;
        _cartService = cartService;
        _orderService = orderService;
        _mapper = mapper;
        _tenantContext = tenantContext;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BotSessionResponse>> StartSessionAsync(BotSessionRequest request)
    {
        Guid tenantId;

        // Security Validation (Rule 1): Resolve restaurant ID securely
        if (!string.IsNullOrWhiteSpace(request.DialedPhoneNumber))
        {
            var mappings = await _unitOfWork.TenantPhoneMappings.FindAsync(m =>
                m.PhoneNumber == request.DialedPhoneNumber &&
                m.IsActive &&
                !m.IsDeleted);

            var mapping = mappings.FirstOrDefault();
            if (mapping == null)
            {
                return ApiResponse<BotSessionResponse>.FailureResponse(
                    new List<string> { $"No active restaurant mapping found for phone number '{request.DialedPhoneNumber}'." },
                    "Mismatched phone mapping.");
            }
            tenantId = mapping.TenantId;
        }
        else if (request.TenantId.HasValue)
        {
            tenantId = request.TenantId.Value;
            var restaurant = await _unitOfWork.Tenants.GetByIdAsync(tenantId);
            if (restaurant == null || restaurant.IsDeleted || !restaurant.IsActive)
            {
                return ApiResponse<BotSessionResponse>.FailureResponse(
                    new List<string> { "Tenant is inactive or does not exist." },
                    "Tenant not found.");
            }
        }
        else
        {
            return ApiResponse<BotSessionResponse>.FailureResponse(
                new List<string> { "Either TenantId or DialedPhoneNumber must be provided." },
                "Missing restaurant identifier.");
        }

        // 1. Check if customer exists by restaurant + phone number
        var customers = await _unitOfWork.Customers.FindAsync(c =>
            c.TenantId == tenantId &&
            c.PhoneNumber == request.PhoneNumber &&
            !c.IsDeleted);

        var customer = customers.FirstOrDefault();
        Guid restaurantCustomerId;

        if (customer == null)
        {
            // Create customer using clean defaults
            var cleanEmail = $"bot_{request.PhoneNumber}_{tenantId}@restaurantbot.com";
            var createRequest = new CreateCustomerRequest
            {
                TenantId = tenantId,
                FirstName = "Bot",
                LastName = "RestaurantCustomer",
                PhoneNumber = request.PhoneNumber,
                Email = cleanEmail
            };

            var createRes = await _customerService.CreateAsync(createRequest);
            if (!createRes.Success)
            {
                return ApiResponse<BotSessionResponse>.FailureResponse(createRes.Errors, "Failed to create customer for bot session.");
            }

            restaurantCustomerId = createRes.Data!.Id;
        }
        else
        {
            restaurantCustomerId = customer.Id;
        }

        // 2. Parse Channel enum
        if (!Enum.TryParse<Channel>(request.Channel, true, out var channelEnum))
        {
            return ApiResponse<BotSessionResponse>.FailureResponse(
                new List<string> { $"Invalid channel '{request.Channel}'." });
        }

        // 3. Create bot session
        var sessionId = Guid.NewGuid();
        var session = new BotSession
        {
            TenantId = tenantId,
            RestaurantCustomerId = restaurantCustomerId,
            SessionId = sessionId.ToString(),
            Channel = channelEnum,
            LastActivityDate = DateTime.UtcNow,
            IsActive = true,
            CreatedBy = "BotIntegration"
        };

        await _unitOfWork.BotSessions.AddAsync(session);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Bot Session Started: SessionId={SessionId}, TenantId={TenantId}, RestaurantCustomerId={RestaurantCustomerId}",
            session.SessionId, session.TenantId, session.RestaurantCustomerId);

        var response = new BotSessionResponse
        {
            RestaurantCustomerId = restaurantCustomerId,
            SessionId = sessionId,
            TenantId = tenantId
        };

        return ApiResponse<BotSessionResponse>.SuccessResponse(response, "Bot session started successfully.");
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BotMenuResponse>> GetBotMenuAsync(Guid tenantId)
    {
        var restaurant = await _unitOfWork.Tenants.GetByIdAsync(tenantId);
        if (restaurant == null || restaurant.IsDeleted)
        {
            return ApiResponse<BotMenuResponse>.FailureResponse(
                new List<string> { "Tenant not found." });
        }

        var (items, _) = await _unitOfWork.MenuItems.GetPagedAsync(
            1, 1000,
            m => m.TenantId == tenantId && !m.IsDeleted && m.IsAvailable,
            q => q.OrderBy(m => m.DisplayOrder),
            "MenuItemSpiceLevels.SpiceLevel,MenuItemAddOns.AddOn,Category"
        );

        var categories = items
            .GroupBy(i => i.Category?.Name ?? "General")
            .Select(g => new BotCategoryDto
            {
                Name = g.Key,
                Items = g.Select(i => new BotMenuItemDto
                {
                    Id = i.Id,
                    Name = i.Name,
                    Price = i.Price,
                    AvailableSpiceLevels = i.MenuItemSpiceLevels
                        .Select(ms => ms.SpiceLevel.Name)
                        .ToList(),
                    AvailableAddOns = i.MenuItemAddOns
                        .Select(ma => new BotAddOnDto
                        {
                            Name = ma.AddOn.Name,
                            Price = ma.AddOn.Price
                        })
                        .ToList()
                }).ToList()
            }).ToList();

        _logger.LogInformation("Bot Menu Requested: TenantId={TenantId}", tenantId);

        var response = new BotMenuResponse
        {
            RestaurantName = restaurant.Name,
            Categories = categories
        };

        return ApiResponse<BotMenuResponse>.SuccessResponse(response, "Simplified menu loaded successfully.");
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<MenuSearchResponse>>> SearchMenuAsync(Guid tenantId, string query)
    {
        var normalizedQuery = query.ToLower();
        var (items, _) = await _unitOfWork.MenuItems.GetPagedAsync(
            1, 50,
            m => m.TenantId == tenantId && !m.IsDeleted && m.IsAvailable && m.Name.ToLower().Contains(normalizedQuery),
            null,
            "Category"
        );

        var response = items.Select(i => new MenuSearchResponse
        {
            Id = i.Id,
            Name = i.Name,
            Price = i.Price,
            CategoryName = i.Category?.Name ?? "General"
        }).ToList();

        return ApiResponse<IReadOnlyList<MenuSearchResponse>>.SuccessResponse(response);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BotCartResponse>> AddToCartAsync(BotAddToCartRequest request)
    {
        // 1. Fetch MenuItem with configs
        var itemsResult = await _unitOfWork.MenuItems.GetPagedAsync(
            1, 1,
            m => m.Id == request.MenuItemId && !m.IsDeleted && m.IsAvailable,
            null,
            "MenuItemSpiceLevels.SpiceLevel,MenuItemAddOns.AddOn"
        );
        var menuItem = itemsResult.Items.FirstOrDefault();

        if (menuItem == null)
        {
            return ApiResponse<BotCartResponse>.FailureResponse(
                new List<string> { "Menu item is unavailable or does not exist." });
        }

        // 2. Resolve Spice Level Name case-insensitively
        Guid? spiceLevelId = null;
        if (!string.IsNullOrWhiteSpace(request.SpiceLevelName))
        {
            var spiceMatch = menuItem.MenuItemSpiceLevels
                .FirstOrDefault(ms => ms.SpiceLevel.Name.Equals(request.SpiceLevelName, StringComparison.OrdinalIgnoreCase));

            if (spiceMatch == null)
            {
                return ApiResponse<BotCartResponse>.FailureResponse(
                    new List<string> { $"Spice level '{request.SpiceLevelName}' is not allowed for item '{menuItem.Name}'." });
            }
            spiceLevelId = spiceMatch.SpiceLevelId;
        }

        // 3. Resolve Add-on Names case-insensitively
        var addOnIds = new List<Guid>();
        if (request.AddOnNames != null)
        {
            foreach (var addOnName in request.AddOnNames)
            {
                var addOnMatch = menuItem.MenuItemAddOns
                    .FirstOrDefault(ma => ma.AddOn.Name.Equals(addOnName, StringComparison.OrdinalIgnoreCase));

                if (addOnMatch == null)
                {
                    return ApiResponse<BotCartResponse>.FailureResponse(
                        new List<string> { $"Add-on '{addOnName}' is not configured for item '{menuItem.Name}'." });
                }
                addOnIds.Add(addOnMatch.AddOnId);
            }
        }

        // 4. Delegate to CartService
        var cartRequest = new AddToCartRequest
        {
            RestaurantCustomerId = request.RestaurantCustomerId,
            MenuItemId = request.MenuItemId,
            Quantity = request.Quantity,
            SpiceLevelId = spiceLevelId,
            AddOnIds = addOnIds,
            SpecialInstructions = "Added via AI Bot"
        };

        var cartResult = await _cartService.AddToCartAsync(cartRequest);
        if (!cartResult.Success)
        {
            return ApiResponse<BotCartResponse>.FailureResponse(cartResult.Errors, cartResult.Message);
        }

        _logger.LogInformation("Bot Item Added: MenuItemId={MenuItemId}, RestaurantCustomerId={RestaurantCustomerId}, Qty={Qty}",
            request.MenuItemId, request.RestaurantCustomerId, request.Quantity);

        return MapToBotCartResponse(cartResult.Data!);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BotCartResponse>> GetCartAsync(Guid restaurantCustomerId)
    {
        var cartResult = await _cartService.GetByCustomerIdAsync(restaurantCustomerId);
        if (!cartResult.Success)
        {
            // Return empty cart response instead of 404 for friendlier bot interaction
            return ApiResponse<BotCartResponse>.SuccessResponse(new BotCartResponse
            {
                Items = new List<BotCartItemDto>(),
                Total = 0m
            }, "Cart is empty.");
        }

        return MapToBotCartResponse(cartResult.Data!);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> RemoveCartItemAsync(Guid cartItemId)
    {
        return await _cartService.RemoveCartItemAsync(cartItemId);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BotOrderResponse>> PlaceOrderAsync(BotCheckoutRequest request)
    {
        _logger.LogInformation("Bot Checkout Started: RestaurantCustomerId={RestaurantCustomerId}", request.RestaurantCustomerId);

        var checkoutReq = new CheckoutRequest
        {
            RestaurantCustomerId = request.RestaurantCustomerId,
            PaymentMethod = request.PaymentMethod,
            PickupTime = null,
            CustomerNotes = "Placed via AI Bot"
        };

        var checkoutResult = await _orderService.CheckoutAsync(checkoutReq);
        if (!checkoutResult.Success)
        {
            return ApiResponse<BotOrderResponse>.FailureResponse(checkoutResult.Errors, checkoutResult.Message);
        }

        var orderData = checkoutResult.Data!;
        _logger.LogInformation("Bot Order Created: OrderNumber={OrderNumber}, Total={Total}",
            orderData.OrderNumber, orderData.TotalAmount);

        var response = new BotOrderResponse
        {
            OrderNumber = orderData.OrderNumber,
            Status = orderData.OrderStatus,
            Total = orderData.TotalAmount,
            Message = "Your order has been placed successfully"
        };

        return ApiResponse<BotOrderResponse>.SuccessResponse(response, "Checkout completed successfully.");
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BotOrderResponse>> GetOrderStatusAsync(string orderNumber, string? phoneNumber = null)
    {
        System.Linq.Expressions.Expression<System.Func<RestaurantBotPOC.Domain.Entities.Order, bool>> predicate = o => 
            o.OrderNumber == orderNumber && 
            !o.IsDeleted;

        var tenantId = _tenantContext.TenantId;
        if (tenantId.HasValue)
        {
            predicate = o => 
                o.OrderNumber == orderNumber && 
                !o.IsDeleted && 
                o.TenantId == tenantId.Value;
        }

        if (!string.IsNullOrWhiteSpace(phoneNumber))
        {
            var targetTenant = tenantId;
            predicate = o => 
                o.OrderNumber == orderNumber && 
                !o.IsDeleted && 
                (!targetTenant.HasValue || o.TenantId == targetTenant.Value) &&
                o.RestaurantCustomer != null && 
                o.RestaurantCustomer.PhoneNumber == phoneNumber;
        }

        var (items, _) = await _unitOfWork.Orders.GetPagedAsync(
            pageNumber: 1,
            pageSize: 1,
            predicate: predicate,
            orderBy: null,
            includeProperties: "RestaurantCustomer");

        var order = items.FirstOrDefault();

        if (order == null)
        {
            return ApiResponse<BotOrderResponse>.FailureResponse(
                new List<string> { $"Order '{orderNumber}' not found." });
        }

        string friendlyMessage = order.OrderStatus switch
        {
            OrderStatus.New => "Your order has been placed successfully",
            OrderStatus.Accepted => "Your order has been accepted",
            OrderStatus.Preparing => "Your order is being prepared",
            OrderStatus.ReadyForPickup => "Your order is ready for pickup",
            OrderStatus.Completed => "Your order has been completed",
            OrderStatus.Cancelled => "Your order has been cancelled",
            _ => "Status unknown"
        };

        var response = new BotOrderResponse
        {
            OrderNumber = order.OrderNumber,
            Status = order.OrderStatus.ToString(),
            Total = order.TotalAmount,
            Message = friendlyMessage
        };

        return ApiResponse<BotOrderResponse>.SuccessResponse(response);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BotTenantResponse>> GetRestaurantDetailsAsync(Guid tenantId)
    {
        var restaurant = await _unitOfWork.Tenants.GetByIdAsync(tenantId);
        if (restaurant == null || restaurant.IsDeleted)
        {
            return ApiResponse<BotTenantResponse>.FailureResponse(
                new List<string> { "Tenant not found." });
        }

        var response = new BotTenantResponse
        {
            Id = restaurant.Id,
            Name = restaurant.Name,
            Description = restaurant.Description,
            PhoneNumber = restaurant.PhoneNumber,
            Address = string.IsNullOrEmpty(restaurant.AddressLine1)
                ? ""
                : $"{restaurant.AddressLine1}, {restaurant.City}, {restaurant.State} {restaurant.PostalCode}",
            BusinessHours = restaurant.BusinessHoursJson,
            IsOpen = restaurant.IsOpen,
            ClosedMessage = restaurant.ClosedMessage
        };

        return ApiResponse<BotTenantResponse>.SuccessResponse(response);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BotCartResponse>> UpdateCartItemQuantityAsync(Guid cartItemId, int newQuantity)
    {
        var cartItemsResult = await _unitOfWork.CartItems.GetPagedAsync(
            1, 1, ci => ci.Id == cartItemId && !ci.IsDeleted, null, "CartItemAddOns");
        var cartItem = cartItemsResult.Items.FirstOrDefault();

        if (cartItem == null)
        {
            return ApiResponse<BotCartResponse>.FailureResponse(
                new List<string> { "Cart item not found." });
        }

        var cart = await _unitOfWork.Carts.GetByIdAsync(cartItem.CartId);
        if (cart == null || cart.IsDeleted)
        {
            return ApiResponse<BotCartResponse>.FailureResponse(
                new List<string> { "Cart associated with the item is inactive or missing." });
        }

        var updateRequest = new UpdateCartItemRequest
        {
            Quantity = newQuantity,
            SpiceLevelId = cartItem.SpiceLevelId,
            AddOnIds = cartItem.CartItemAddOns.Select(cia => cia.AddOnId).ToList(),
            SpecialInstructions = cartItem.SpecialInstructions
        };

        var updateResult = await _cartService.UpdateCartItemAsync(cartItemId, updateRequest);
        if (!updateResult.Success)
        {
            return ApiResponse<BotCartResponse>.FailureResponse(updateResult.Errors, updateResult.Message);
        }

        return MapToBotCartResponse(updateResult.Data!);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<bool>> ClearCartAsync(Guid restaurantCustomerId)
    {
        return await _cartService.ClearCartAsync(restaurantCustomerId);
    }

    // -----------------------------------------------------------------------
    // Private Helpers
    // -----------------------------------------------------------------------

    private ApiResponse<BotCartResponse> MapToBotCartResponse(CartDto cart)
    {
        var items = cart.Items.Select(ci =>
        {
            var spicePart = !string.IsNullOrEmpty(ci.SpiceLevelName) ? $"{ci.SpiceLevelName} spice" : "";
            var addOnsPart = ci.AddOns.Any() ? string.Join(", ", ci.AddOns.Select(a => a.Name)) : "";
            var customization = string.Join(" + ", new[] { spicePart, addOnsPart }.Where(s => !string.IsNullOrEmpty(s)));

            return new BotCartItemDto
            {
                CartItemId = ci.Id,
                Name = ci.MenuItemName,
                Quantity = ci.Quantity,
                Customization = string.IsNullOrEmpty(customization) ? "No customization" : customization,
                Price = ci.TotalPrice // TotalPrice already has (BasePrice + AddOnsPrice) * Quantity
            };
        }).ToList();

        // Use CartDto.Total which already correctly computes: Subtotal + AddOnsTotal + Tax
        var botCart = new BotCartResponse
        {
            Items = items,
            Total = cart.Total
        };

        return ApiResponse<BotCartResponse>.SuccessResponse(botCart);
    }
}
