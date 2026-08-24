using FluentValidation;
using Modules.Restaurant.Contracts.DTOs.Bot;
using Modules.Restaurant.Domain.Enums;

namespace Modules.Restaurant.Application.Validators.Bot;

/// <summary>
/// Validates AI checkout requests.
/// </summary>
public class BotCheckoutRequestValidator : AbstractValidator<BotCheckoutRequest>
{
    public BotCheckoutRequestValidator()
    {
        RuleFor(x => x.RestaurantCustomerId)
            .NotEmpty().WithMessage("RestaurantCustomer ID is required.");

        RuleFor(x => x.PaymentMethod)
            .NotEmpty().WithMessage("Payment method is required.")
            .Must(method => Enum.TryParse<PaymentMethod>(method, true, out _))
            .WithMessage("Invalid payment method. Supported values are Card, Cash, Online.");
    }
}
