using FluentValidation;
using Modules.Restaurant.Contracts.DTOs.Bot;

namespace Modules.Restaurant.Application.Validators.Bot;

/// <summary>
/// Validates request to add a menu item to cart via bot.
/// </summary>
public class BotAddToCartRequestValidator : AbstractValidator<BotAddToCartRequest>
{
    public BotAddToCartRequestValidator()
    {
        RuleFor(x => x.RestaurantCustomerId)
            .NotEmpty().WithMessage("RestaurantCustomer ID is required.");

        RuleFor(x => x.MenuItemId)
            .NotEmpty().WithMessage("Menu item ID is required.");

        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than zero.");
    }
}
