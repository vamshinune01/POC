using FluentValidation;
using Modules.Restaurant.Contracts.DTOs.Order;
using Modules.Restaurant.Domain.Enums;

namespace Modules.Restaurant.Application.Validators.Order;

/// <summary>
/// Validator rules for checkout request inputs.
/// </summary>
public class CheckoutRequestValidator : AbstractValidator<CheckoutRequest>
{
    public CheckoutRequestValidator()
    {
        RuleFor(x => x.RestaurantCustomerId)
            .NotEmpty().WithMessage("RestaurantCustomerId is required.");

        RuleFor(x => x.PaymentMethod)
            .NotEmpty().WithMessage("PaymentMethod is required.")
            .Must(IsValidPaymentMethod)
            .WithMessage("PaymentMethod must be one of: Card, Cash, Online (case-insensitive).");

        RuleFor(x => x.PickupTime)
            .Must(time => !time.HasValue || time.Value > DateTime.UtcNow)
            .WithMessage("PickupTime must be in the future.");

        RuleFor(x => x.CustomerNotes)
            .MaximumLength(1000).WithMessage("CustomerNotes cannot exceed 1000 characters.");

        RuleFor(x => x.CardNumber)
            .NotEmpty().WithMessage("CardNumber is required for Card payments.")
            .Matches(@"^\d{13,19}$").WithMessage("CardNumber must be 13 to 19 digits.")
            .When(x => x.PaymentMethod.Equals("Card", StringComparison.OrdinalIgnoreCase));

        RuleFor(x => x.ExpiryDate)
            .NotEmpty().WithMessage("ExpiryDate is required for Card payments.")
            .Matches(@"^(0[1-9]|1[0-2])\/?([0-9]{2})$").WithMessage("ExpiryDate must be in MM/YY format.")
            .When(x => x.PaymentMethod.Equals("Card", StringComparison.OrdinalIgnoreCase));

        RuleFor(x => x.Cvv)
            .NotEmpty().WithMessage("Cvv is required for Card payments.")
            .Matches(@"^\d{3,4}$").WithMessage("Cvv must be 3 or 4 digits.")
            .When(x => x.PaymentMethod.Equals("Card", StringComparison.OrdinalIgnoreCase));
    }

    private bool IsValidPaymentMethod(string method)
    {
        return Enum.TryParse<PaymentMethod>(method, true, out _);
    }
}
