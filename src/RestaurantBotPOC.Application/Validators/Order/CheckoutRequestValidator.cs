using FluentValidation;
using RestaurantBotPOC.Contracts.DTOs.Order;
using RestaurantBotPOC.Domain.Enums;

namespace RestaurantBotPOC.Application.Validators.Order;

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
    }

    private bool IsValidPaymentMethod(string method)
    {
        return Enum.TryParse<PaymentMethod>(method, true, out _);
    }
}
