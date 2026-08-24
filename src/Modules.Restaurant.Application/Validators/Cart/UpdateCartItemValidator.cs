using FluentValidation;
using Modules.Restaurant.Contracts.DTOs.Cart;

namespace Modules.Restaurant.Application.Validators.Cart;

/// <summary>
/// Validates requests to update an existing cart item.
/// </summary>
public class UpdateCartItemValidator : AbstractValidator<UpdateCartItemRequest>
{
    public UpdateCartItemValidator()
    {
        RuleFor(x => x.Quantity)
            .GreaterThan(0).WithMessage("Quantity must be greater than zero.");
    }
}
