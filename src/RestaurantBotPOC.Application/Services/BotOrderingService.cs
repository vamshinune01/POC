using AutoMapper;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Bot;
using RestaurantBotPOC.Contracts.DTOs.Cart;
using RestaurantBotPOC.Contracts.DTOs.Customer;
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
    private readonly ILogger<BotOrderingService> _logger;

    public BotOrderingService(
        IUnitOfWork unitOfWork,
        ICustomerService customerService,
        ICartService cartService,
        IOrderService orderService,
        IMapper mapper,
        ILogger<BotOrderingService> logger)
    {
        _unitOfWork = unitOfWork;
        _customerService = customerService;
        _cartService = cartService;
        _orderService = orderService;
        _mapper = mapper;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BotSessionResponse>> StartSessionAsync(BotSessionRequest request)
    {
        // 1. Check if customer exists by restaurant + phone number
        var customers = await _unitOfWork.Customers.FindAsync(c =>
            c.RestaurantId == request.RestaurantId &&
            c.PhoneNumber == request.PhoneNumber &&
            !c.IsDeleted);

        var customer = customers.FirstOrDefault();
        Guid customerId;

        if (customer == null)
        {
            // Create customer using clean defaults
            var cleanEmail = $"bot_{request.PhoneNumber}_{request.RestaurantId}@restaurantbot.com";
            var createRequest = new CreateCustomerRequest
            {
                RestaurantId = request.RestaurantId,
                FirstName = "Bot",
                LastName = "Customer",
                PhoneNumber = request.PhoneNumber,
                Email = cleanEmail
            };

            var createRes = await _customerService.CreateAsync(createRequest);
            if (!createRes.Success)
            {
                return ApiResponse<BotSessionResponse>.FailureResponse(createRes.Errors, "Failed to create customer for bot session.");
            }

            customerId = createRes.Data!.Id;
        }
        else
        {
            customerId = customer.Id;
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
            RestaurantId = request.RestaurantId,
            CustomerId = customerId,
            SessionId = sessionId.ToString(),
            Channel = channelEnum,
            LastActivityDate = DateTime.UtcNow,
            IsActive = true,
            CreatedBy = "BotIntegration"
        };

        await _unitOfWork.BotSessions.AddAsync(session);
        await _unitOfWork.SaveChangesAsync();

        _logger.LogInformation("Bot Session Started: SessionId={SessionId}, RestaurantId={RestaurantId}, CustomerId={CustomerId}",
            session.SessionId, session.RestaurantId, session.CustomerId);

        var response = new BotSessionResponse
        {
            CustomerId = customerId,
            SessionId = sessionId,
            RestaurantId = request.RestaurantId
        };

        return ApiResponse<BotSessionResponse>.SuccessResponse(response, "Bot session started successfully.");
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BotMenuResponse>> GetBotMenuAsync(Guid restaurantId)
    {
        var restaurant = await _unitOfWork.Restaurants.GetByIdAsync(restaurantId);
        if (restaurant == null || restaurant.IsDeleted)
        {
            return ApiResponse<BotMenuResponse>.FailureResponse(
                new List<string> { "Restaurant not found." });
        }

        var (items, _) = await _unitOfWork.MenuItems.GetPagedAsync(
            1, 1000,
            m => m.RestaurantId == restaurantId && !m.IsDeleted && m.IsAvailable,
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

        _logger.LogInformation("Bot Menu Requested: RestaurantId={RestaurantId}", restaurantId);

        var response = new BotMenuResponse
        {
            RestaurantName = restaurant.Name,
            Categories = categories
        };

        return ApiResponse<BotMenuResponse>.SuccessResponse(response, "Simplified menu loaded successfully.");
    }

    /// <inheritdoc />
    public async Task<ApiResponse<IReadOnlyList<MenuSearchResponse>>> SearchMenuAsync(Guid restaurantId, string query)
    {
        var normalizedQuery = query.ToLower();
        var (items, _) = await _unitOfWork.MenuItems.GetPagedAsync(
            1, 50,
            m => m.RestaurantId == restaurantId && !m.IsDeleted && m.IsAvailable && m.Name.ToLower().Contains(normalizedQuery),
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
            CustomerId = request.CustomerId,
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

        _logger.LogInformation("Bot Item Added: MenuItemId={MenuItemId}, CustomerId={CustomerId}, Qty={Qty}",
            request.MenuItemId, request.CustomerId, request.Quantity);

        return MapToBotCartResponse(cartResult.Data!);
    }

    /// <inheritdoc />
    public async Task<ApiResponse<BotCartResponse>> GetCartAsync(Guid customerId)
    {
        var cartResult = await _cartService.GetByCustomerIdAsync(customerId);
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
        _logger.LogInformation("Bot Checkout Started: CustomerId={CustomerId}", request.CustomerId);

        var checkoutReq = new CheckoutRequest
        {
            CustomerId = request.CustomerId,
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
    public async Task<ApiResponse<BotOrderResponse>> GetOrderStatusAsync(string orderNumber)
    {
        var orders = await _unitOfWork.Orders.FindAsync(o => o.OrderNumber == orderNumber && !o.IsDeleted);
        var order = orders.FirstOrDefault();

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
