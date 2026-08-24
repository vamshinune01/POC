using FluentValidation;
using Modules.Restaurant.Contracts.DTOs.Order;
using Modules.Restaurant.Domain.Enums;

namespace Modules.Restaurant.Application.Validators.Order;

/// <summary>
/// Validator rules for order status update inputs.
/// </summary>
public class UpdateOrderStatusRequestValidator : AbstractValidator<UpdateOrderStatusRequest>
{
    public UpdateOrderStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty().WithMessage("Status is required.")
            .Must(IsValidOrderStatus)
            .WithMessage("Status must be a valid order status value (Accepted, Preparing, ReadyForPickup, Completed, Cancelled).");
    }

    private bool IsValidOrderStatus(string status)
    {
        return Enum.TryParse<OrderStatus>(status, true, out _);
    }
}
