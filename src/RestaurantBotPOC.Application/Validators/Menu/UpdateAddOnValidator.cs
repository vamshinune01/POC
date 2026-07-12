using FluentValidation;
using RestaurantBotPOC.Contracts.DTOs.Menu;

namespace RestaurantBotPOC.Application.Validators.Menu;

/// <summary>
/// Validation rules for updating a menu add-on.
/// </summary>
public class UpdateAddOnValidator : AbstractValidator<UpdateAddOnRequest>
{
    public UpdateAddOnValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Add-on ID is required.");

        RuleFor(x => x.RestaurantId)
            .NotEmpty().WithMessage("Restaurant ID is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Add-on name is required.")
            .MaximumLength(100).WithMessage("Add-on name cannot exceed 100 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters.")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than zero.");

        RuleFor(x => x.DisplayOrder)
            .GreaterThanOrEqualTo(0).WithMessage("Display order must be a positive integer.");
    }
}
