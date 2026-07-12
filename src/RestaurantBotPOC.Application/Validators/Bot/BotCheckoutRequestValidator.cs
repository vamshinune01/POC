using FluentValidation;
using RestaurantBotPOC.Contracts.DTOs.Bot;
using RestaurantBotPOC.Domain.Enums;

namespace RestaurantBotPOC.Application.Validators.Bot;

/// <summary>
/// Validates AI checkout requests.
/// </summary>
public class BotCheckoutRequestValidator : AbstractValidator<BotCheckoutRequest>
{
    public BotCheckoutRequestValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty().WithMessage("Customer ID is required.");

        RuleFor(x => x.PaymentMethod)
            .NotEmpty().WithMessage("Payment method is required.")
            .Must(method => Enum.TryParse<PaymentMethod>(method, true, out _))
            .WithMessage("Invalid payment method. Supported values are Card, Cash, Online.");
    }
}
