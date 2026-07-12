using FluentValidation;
using RestaurantBotPOC.Contracts.DTOs.Restaurant;

namespace RestaurantBotPOC.Application.Validators.Restaurant;

/// <summary>
/// Validation rules for updating a restaurant.
/// </summary>
public class UpdateRestaurantValidator : AbstractValidator<UpdateRestaurantRequest>
{
    public UpdateRestaurantValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Restaurant ID is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Restaurant name is required.")
            .MaximumLength(150).WithMessage("Restaurant name cannot exceed 150 characters.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Phone number is required.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email address is required.")
            .EmailAddress().WithMessage("A valid email address is required.");

        RuleFor(x => x.Website)
            .MaximumLength(200).WithMessage("Website URL cannot exceed 200 characters.")
            .When(x => !string.IsNullOrEmpty(x.Website));

        RuleFor(x => x.TaxPercentage)
            .InclusiveBetween(0, 100).WithMessage("Tax percentage must be between 0 and 100.");

        RuleFor(x => x.PickupPreparationTimeMinutes)
            .GreaterThan(0).WithMessage("Pickup preparation time must be greater than zero.");

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency code is required.")
            .MaximumLength(10).WithMessage("Currency code cannot exceed 10 characters.");
    }
}
