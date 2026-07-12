using FluentValidation;
using RestaurantBotPOC.Contracts.DTOs.Cart;

namespace RestaurantBotPOC.Application.Validators.Cart;

/// <summary>
/// Validates requests to add items to a shopping cart.
/// </summary>
public class AddToCartValidator : AbstractValidator<AddToCartRequest>
{
    public AddToCartValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("Customer ID is required.");

        RuleFor(x => x.MenuItemId)
            .NotEmpty().WithMessage("Menu item ID is required.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than zero.");
    }
}
