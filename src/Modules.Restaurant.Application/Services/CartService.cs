using AutoMapper;
using Microsoft.Extensions.Logging;
using Modules.Restaurant.Application.Interfaces;
using RestaurantBotPOC.Contracts.Common;
using Modules.Restaurant.Contracts.DTOs.Cart;
using Modules.Restaurant.Domain.Entities;
using Modules.Restaurant.Domain.Interfaces;
using RestaurantBotPOC.Platform.Core.Interfaces;

namespace Modules.Restaurant.Application.Services;

/// <summary>
/// Implements customer shopping cart workflows.
/// </summary>
public class CartService : ICartService
{
    private readonly IRestaurantUnitOfWork _unitOfWork;
    private readonly ITenantRepository _tenantRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<CartService> _logger;
    private readonly ITenantContext _tenantContext;
    private readonly IOtpService _otpService;

    public CartService(
        IRestaurantUnitOfWork unitOfWork,
        ITenantRepository tenantRepository,
        IMapper mapper,
        ILogger<CartService> logger,
        ITenantContext tenantContext,
        IOtpService otpService)
    {
        _unitOfWork = unitOfWork;
        _tenantRepository = tenantRepository;
        _mapper = mapper;
        _logger = logger;
        _tenantContext = tenantContext;
        _otpService = otpService;
    }

    /// <summary>
    /// A GUID existing within the resolved tenant is not authorization by itself - this confirms
    /// the caller's current session is OTP-verified for this specific customer's real phone
    /// number, closing the IDOR gap where any caller who knows/guesses a cartItemId/
    /// restaurantCustomerId could act on another customer's cart.
    /// </summary>
    private async Task<string?> GetPhoneVerificationFailureAsync(RestaurantCustomer customer)
    {
        if (!await _otpService.IsPhoneVerifiedAsync(customer.PhoneNumber, customer.TenantId))
        {
            return "Phone verification required. Please verify your phone number via OTP before accessing this resource.";
        }
        return null;
    }

    /// <summary>
    /// Ensures tenant context is established before any tenant-scoped query runs. Callers
    /// reached through an authenticated/credentialed path (bot credential, JWT) already have
    /// context set by the time they reach this service; anonymous customer-facing callers
    /// (CartController) do not, so this resolves it from the customer's own record, bypassing
    /// the tenant filter since the tenant isn't known yet.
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

    /// <summary>
    /// Same as <see cref="EnsureTenantContextFromCustomerAsync"/> but resolves via a cart item's
    /// own cart record, since CartItem itself carries no TenantId.
    /// </summary>
    private async Task<bool> EnsureTenantContextFromCartItemAsync(Guid cartItemId)
    {
        if (_tenantContext.TenantId.HasValue)
        {
            return true;
        }

        var cartItems = await _unitOfWork.CartItems.FindIgnoringTenantScopeAsync(
            ci => ci.Id == cartItemId && !ci.IsDeleted);
        var cartItem = cartItems.FirstOrDefault();
        if (cartItem == null)
        {
            return false;
        }

        var carts = await _unitOfWork.Carts.FindIgnoringTenantScopeAsync(c => c.Id == cartItem.CartId && !c.IsDeleted);
        var cart = carts.FirstOrDefault();
        if (cart == null)
        {
            return false;
        }

        _tenantContext.SetTenantId(cart.TenantId);
        return true;
    }

    public async Task<ApiResponse<CartDto>> AddToCartAsync(AddToCartRequest request)
    {
        if (!await EnsureTenantContextFromCustomerAsync(request.RestaurantCustomerId))
        {
            return ApiResponse<CartDto>.FailureResponse(
                new List<string> { $"RestaurantCustomer with ID {request.RestaurantCustomerId} does not exist." });
        }

        // 1. Validate RestaurantCustomer
        var customer = await _unitOfWork.Customers.GetByIdAsync(request.RestaurantCustomerId);
        if (customer == null || customer.IsDeleted)
        {
            return ApiResponse<CartDto>.FailureResponse(
                new List<string> { $"RestaurantCustomer with ID {request.RestaurantCustomerId} does not exist." });
        }

        var phoneVerificationFailure = await GetPhoneVerificationFailureAsync(customer);
        if (phoneVerificationFailure != null)
        {
            return ApiResponse<CartDto>.FailureResponse(new List<string> { phoneVerificationFailure });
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
        if (!await EnsureTenantContextFromCustomerAsync(restaurantCustomerId))
        {
            return ApiResponse<CartDto>.FailureResponse(
                new List<string> { "No active cart found for this customer." });
        }

        var customer = await _unitOfWork.Customers.GetByIdAsync(restaurantCustomerId);
        if (customer == null || customer.IsDeleted)
        {
            return ApiResponse<CartDto>.FailureResponse(
                new List<string> { "No active cart found for this customer." });
        }

        var phoneVerificationFailure = await GetPhoneVerificationFailureAsync(customer);
        if (phoneVerificationFailure != null)
        {
            return ApiResponse<CartDto>.FailureResponse(new List<string> { phoneVerificationFailure });
        }

        var cart = await _unitOfWork.Carts.GetByCustomerIdWithDetailsAsync(restaurantCustomerId);
        if (cart == null)
        {
            return ApiResponse<CartDto>.FailureResponse(
                new List<string> { "No active cart found for this customer." });
        }

        var settings = (await _unitOfWork.RestaurantTenantSettings.FindAsync(s => s.TenantId == cart.TenantId)).FirstOrDefault();
        var taxPercentage = settings?.TaxPercentage ?? 0m;

        var dto = _mapper.Map<CartDto>(cart);
        dto.TaxPercentage = taxPercentage;

        return ApiResponse<CartDto>.SuccessResponse(dto);
    }

    public async Task<ApiResponse<CartDto>> UpdateCartItemAsync(Guid cartItemId, UpdateCartItemRequest request)
    {
        if (!await EnsureTenantContextFromCartItemAsync(cartItemId))
        {
            return ApiResponse<CartDto>.FailureResponse(new List<string> { "Cart item not found." });
        }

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

        var owningCustomer = await _unitOfWork.Customers.GetByIdAsync(cart.RestaurantCustomerId);
        if (owningCustomer == null || owningCustomer.IsDeleted)
        {
            return ApiResponse<CartDto>.FailureResponse(new List<string> { "Cart item not found." });
        }

        var phoneVerificationFailure = await GetPhoneVerificationFailureAsync(owningCustomer);
        if (phoneVerificationFailure != null)
        {
            return ApiResponse<CartDto>.FailureResponse(new List<string> { phoneVerificationFailure });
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
        if (!await EnsureTenantContextFromCartItemAsync(cartItemId))
        {
            return ApiResponse<bool>.FailureResponse(new List<string> { "Cart item not found." });
        }

        var cartItem = await _unitOfWork.CartItems.GetByIdAsync(cartItemId);
        if (cartItem == null || cartItem.IsDeleted)
        {
            return ApiResponse<bool>.FailureResponse(
                new List<string> { "Cart item not found." });
        }

        var owningCart = await _unitOfWork.Carts.GetByIdAsync(cartItem.CartId);
        if (owningCart == null || owningCart.IsDeleted)
        {
            return ApiResponse<bool>.FailureResponse(new List<string> { "Cart item not found." });
        }

        var owningCustomer = await _unitOfWork.Customers.GetByIdAsync(owningCart.RestaurantCustomerId);
        if (owningCustomer == null || owningCustomer.IsDeleted)
        {
            return ApiResponse<bool>.FailureResponse(new List<string> { "Cart item not found." });
        }

        var phoneVerificationFailure = await GetPhoneVerificationFailureAsync(owningCustomer);
        if (phoneVerificationFailure != null)
        {
            return ApiResponse<bool>.FailureResponse(new List<string> { phoneVerificationFailure });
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
        if (!await EnsureTenantContextFromCustomerAsync(restaurantCustomerId))
        {
            return ApiResponse<bool>.FailureResponse(new List<string> { "No active cart found to clear." });
        }

        var customer = await _unitOfWork.Customers.GetByIdAsync(restaurantCustomerId);
        if (customer == null || customer.IsDeleted)
        {
            return ApiResponse<bool>.FailureResponse(new List<string> { "No active cart found to clear." });
        }

        var phoneVerificationFailure = await GetPhoneVerificationFailureAsync(customer);
        if (phoneVerificationFailure != null)
        {
            return ApiResponse<bool>.FailureResponse(new List<string> { phoneVerificationFailure });
        }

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
