using FluentValidation;
using Modules.Restaurant.Contracts.DTOs.Cart;

namespace Modules.Restaurant.Application.Validators.Cart;

/// <summary>
/// Validates requests to add items to a shopping cart.
/// </summary>
public class AddToCartValidator : AbstractValidator<AddToCartRequest>
{
    public AddToCartValidator()
    {
        RuleFor(x => x.RestaurantCustomerId)
            .NotEmpty().WithMessage("RestaurantCustomer ID is required.");

        RuleFor(x => x.MenuItemId)
            .NotEmpty().WithMessage("Menu item ID is required.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than zero.");
    }
}
