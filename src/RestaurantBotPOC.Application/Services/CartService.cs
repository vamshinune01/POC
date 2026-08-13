using AutoMapper;
using Microsoft.Extensions.Logging;
using RestaurantBotPOC.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using RestaurantBotPOC.Contracts.DTOs.Cart;
using RestaurantBotPOC.Domain.Entities;
using RestaurantBotPOC.Domain.Interfaces;

namespace RestaurantBotPOC.Application.Services;

/// <summary>
/// Implements customer shopping cart workflows.
/// </summary>
public class CartService : ICartService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ILogger<CartService> _logger;

    public CartService(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        ILogger<CartService> logger)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<ApiResponse<CartDto>> AddToCartAsync(AddToCartRequest request)
    {
        // 1. Validate RestaurantCustomer
        var customer = await _unitOfWork.Customers.GetByIdAsync(request.RestaurantCustomerId);
        if (customer == null || customer.IsDeleted)
        {
            return ApiResponse<CartDto>.FailureResponse(
                new List<string> { $"RestaurantCustomer with ID {request.RestaurantCustomerId} does not exist." });
        }

        // 2. Validate MenuItem
        // Load with includes to validate spice levels and add-ons
        var itemsResult = await _unitOfWork.MenuItems.GetPagedAsync(
            1, 1, m => m.Id == request.MenuItemId, null, "MenuItemSpiceLevels,MenuItemAddOns");
        var menuItem = itemsResult.Items.FirstOrDefault();

        if (menuItem == null || menuItem.IsDeleted)
        {
            return ApiResponse<CartDto>.FailureResponse(
                new List<string> { "The requested menu item does not exist." });
        }

        // Validate menu item belongs to restaurant
        if (menuItem.TenantId != customer.TenantId)
        {
            return ApiResponse<CartDto>.FailureResponse(
                new List<string> { "This menu item does not belong to the customer's restaurant." });
        }

        // Validate menu item availability
        if (!menuItem.IsAvailable)
        {
            return ApiResponse<CartDto>.FailureResponse(
                new List<string> { "This menu item is currently unavailable." });
        }

        // 3. Validate Spice Level
        if (request.SpiceLevelId.HasValue)
        {
            var isSpiceAllowed = menuItem.MenuItemSpiceLevels.Any(ms => ms.SpiceLevelId == request.SpiceLevelId.Value);
            if (!isSpiceAllowed)
            {
                return ApiResponse<CartDto>.FailureResponse(
                    new List<string> { "The selected spice level is not configured for this menu item." });
            }
        }

        // 4. Validate Add-ons
        if (request.AddOnIds != null && request.AddOnIds.Any())
        {
            foreach (var addOnId in request.AddOnIds)
            {
                // Verify add-on exists and is active
                var addOn = await _unitOfWork.AddOns.GetByIdAsync(addOnId);
                if (addOn == null || addOn.IsDeleted || !addOn.IsAvailable)
                {
                    return ApiResponse<CartDto>.FailureResponse(
                        new List<string> { $"Add-on with ID {addOnId} is unavailable." });
                }

                // Verify add-on is linked to this menu item
                var isAddOnLinked = menuItem.MenuItemAddOns.Any(ma => ma.AddOnId == addOnId);
                if (!isAddOnLinked)
                {
                    return ApiResponse<CartDto>.FailureResponse(
                        new List<string> { $"Add-on '{addOn.Name}' is not available for this menu item." });
                }
            }
        }

        // 5. Get or Create Cart
        var cart = await _unitOfWork.Carts.GetByCustomerIdWithDetailsAsync(request.RestaurantCustomerId);
        if (cart == null)
        {
            cart = new Cart
            {
                RestaurantCustomerId = request.RestaurantCustomerId,
                TenantId = customer.TenantId,
                CreatedBy = "CustomerSystem"
            };
            await _unitOfWork.Carts.AddAsync(cart);
            await _unitOfWork.SaveChangesAsync(); // Generate cart ID
            _logger.LogInformation("Cart Created for RestaurantCustomer {RestaurantCustomerId}, Tenant {TenantId}", 
                customer.Id, customer.TenantId);
        }

        // 6. Check if exact item exists to merge quantity
        var existingItem = cart.CartItems.FirstOrDefault(ci =>
            ci.MenuItemId == request.MenuItemId &&
            ci.SpiceLevelId == request.SpiceLevelId &&
            ci.SpecialInstructions == request.SpecialInstructions &&
            ci.CartItemAddOns.Count == request.AddOnIds.Count &&
            ci.CartItemAddOns.All(cia => request.AddOnIds.Contains(cia.AddOnId)));

        if (existingItem != null)
        {
            existingItem.Quantity += request.Quantity;
            existingItem.ModifiedDate = DateTime.UtcNow;
            existingItem.ModifiedBy = "CustomerSystem";
            _logger.LogInformation("Incremented quantity of MenuItem {MenuItemId} in Cart {CartId} to {Qty}", 
                request.MenuItemId, cart.Id, existingItem.Quantity);
        }
        else
        {
            var cartItem = new CartItem
            {
                CartId = cart.Id,
                MenuItemId = request.MenuItemId,
                Quantity = request.Quantity,
                UnitPrice = menuItem.Price,
                SpiceLevelId = request.SpiceLevelId,
                SpecialInstructions = request.SpecialInstructions,
                CreatedBy = "CustomerSystem"
            };

            if (request.AddOnIds != null)
            {
                foreach (var addOnId in request.AddOnIds)
                {
                    var addOn = await _unitOfWork.AddOns.GetByIdAsync(addOnId);
                    cartItem.CartItemAddOns.Add(new CartItemAddOn
                    {
                        AddOnId = addOnId,
                        Price = addOn!.Price
                    });
                }
            }

            cart.CartItems.Add(cartItem);
            _logger.LogInformation("Added MenuItem {MenuItemId} to Cart {CartId} with Qty {Qty}", 
                request.MenuItemId, cart.Id, request.Quantity);
        }

        await _unitOfWork.SaveChangesAsync();

        return await GetByCustomerIdAsync(request.RestaurantCustomerId);
    }

    public async Task<ApiResponse<CartDto>> GetByCustomerIdAsync(Guid restaurantCustomerId)
    {
        var cart = await _unitOfWork.Carts.GetByCustomerIdWithDetailsAsync(restaurantCustomerId);
        if (cart == null)
        {
            return ApiResponse<CartDto>.FailureResponse(
                new List<string> { "No active cart found for this customer." });
        }

        var restaurant = await _unitOfWork.Tenants.GetByIdAsync(cart.TenantId);
        var taxPercentage = restaurant?.TaxPercentage ?? 0m;

        var dto = _mapper.Map<CartDto>(cart);
        dto.TaxPercentage = taxPercentage;

        return ApiResponse<CartDto>.SuccessResponse(dto);
    }

    public async Task<ApiResponse<CartDto>> UpdateCartItemAsync(Guid cartItemId, UpdateCartItemRequest request)
    {
        // 1. Fetch CartItem with selected add-ons eagerly loaded
        var cartItemsResult = await _unitOfWork.CartItems.GetPagedAsync(
            1, 1, ci => ci.Id == cartItemId, null, "CartItemAddOns");
        var cartItem = cartItemsResult.Items.FirstOrDefault();
        if (cartItem == null || cartItem.IsDeleted)
        {
            return ApiResponse<CartDto>.FailureResponse(
                new List<string> { "Cart item not found." });
        }

        // Fetch Cart
        var cart = await _unitOfWork.Carts.GetByIdAsync(cartItem.CartId);
        if (cart == null || cart.IsDeleted)
        {
            return ApiResponse<CartDto>.FailureResponse(
                new List<string> { "Cart associated with the item is inactive or missing." });
        }

        // 2. Validate MenuItem options
        var itemsResult = await _unitOfWork.MenuItems.GetPagedAsync(
            1, 1, m => m.Id == cartItem.MenuItemId, null, "MenuItemSpiceLevels,MenuItemAddOns");
        var menuItem = itemsResult.Items.FirstOrDefault();
        if (menuItem == null)
        {
            return ApiResponse<CartDto>.FailureResponse(
                new List<string> { "The menu item linked to this cart item no longer exists." });
        }

        // Validate Spice Level
        if (request.SpiceLevelId.HasValue)
        {
            var isSpiceAllowed = menuItem.MenuItemSpiceLevels.Any(ms => ms.SpiceLevelId == request.SpiceLevelId.Value);
            if (!isSpiceAllowed)
            {
                return ApiResponse<CartDto>.FailureResponse(
                    new List<string> { "The selected spice level is not configured for this menu item." });
            }
        }

        // Validate Add-ons
        if (request.AddOnIds != null && request.AddOnIds.Any())
        {
            foreach (var addOnId in request.AddOnIds)
            {
                var addOn = await _unitOfWork.AddOns.GetByIdAsync(addOnId);
                if (addOn == null || addOn.IsDeleted || !addOn.IsAvailable)
                {
                    return ApiResponse<CartDto>.FailureResponse(
                        new List<string> { $"Add-on with ID {addOnId} is unavailable." });
                }

                var isAddOnLinked = menuItem.MenuItemAddOns.Any(ma => ma.AddOnId == addOnId);
                if (!isAddOnLinked)
                {
                    return ApiResponse<CartDto>.FailureResponse(
                        new List<string> { $"Add-on '{addOn.Name}' is not configured for this menu item." });
                }
            }
        }

        // 3. Update core fields
        cartItem.Quantity = request.Quantity;
        cartItem.SpiceLevelId = request.SpiceLevelId;
        cartItem.SpecialInstructions = request.SpecialInstructions;
        cartItem.ModifiedDate = DateTime.UtcNow;
        cartItem.ModifiedBy = "CustomerSystem";

        // 4. Update Add-ons collection
        cartItem.CartItemAddOns.Clear();
        if (request.AddOnIds != null)
        {
            foreach (var addOnId in request.AddOnIds)
            {
                var addOn = await _unitOfWork.AddOns.GetByIdAsync(addOnId);
                cartItem.CartItemAddOns.Add(new CartItemAddOn
                {
                    AddOnId = addOnId,
                    Price = addOn!.Price
                });
            }
        }

        await _unitOfWork.SaveChangesAsync();
        _logger.LogInformation("Cart Item Updated: ID {CartItemId}, Quantity: {Qty} in Cart {CartId}", 
            cartItemId, request.Quantity, cartItem.CartId);

        return await GetByCustomerIdAsync(cart.RestaurantCustomerId);
    }

    public async Task<ApiResponse<bool>> RemoveCartItemAsync(Guid cartItemId)
    {
        var cartItem = await _unitOfWork.CartItems.GetByIdAsync(cartItemId);
        if (cartItem == null || cartItem.IsDeleted)
        {
            return ApiResponse<bool>.FailureResponse(
                new List<string> { "Cart item not found." });
        }

        cartItem.IsDeleted = true;
        cartItem.ModifiedDate = DateTime.UtcNow;
        cartItem.ModifiedBy = "CustomerSystem";

        await _unitOfWork.SaveChangesAsync();
        _logger.LogInformation("Cart Item Removed: ID {CartItemId} from Cart {CartId}", 
            cartItemId, cartItem.CartId);

        return ApiResponse<bool>.SuccessResponse(true, "Cart item removed successfully.");
    }

    public async Task<ApiResponse<bool>> ClearCartAsync(Guid restaurantCustomerId)
    {
        var cart = await _unitOfWork.Carts.GetByCustomerIdWithDetailsAsync(restaurantCustomerId);
        if (cart == null)
        {
            return ApiResponse<bool>.FailureResponse(
                new List<string> { "No active cart found to clear." });
        }

        // Soft delete the cart itself
        cart.IsDeleted = true;
        cart.ModifiedDate = DateTime.UtcNow;
        cart.ModifiedBy = "CustomerSystem";

        // Soft delete all items inside the cart
        foreach (var item in cart.CartItems)
        {
            item.IsDeleted = true;
            item.ModifiedDate = DateTime.UtcNow;
            item.ModifiedBy = "CustomerSystem";
        }

        await _unitOfWork.SaveChangesAsync();
        _logger.LogInformation("Cart Cleared for RestaurantCustomer ID {RestaurantCustomerId}", restaurantCustomerId);

        return ApiResponse<bool>.SuccessResponse(true, "Cart cleared successfully.");
    }
}
