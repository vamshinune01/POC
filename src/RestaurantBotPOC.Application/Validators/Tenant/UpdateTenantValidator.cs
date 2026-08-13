using FluentValidation;
using RestaurantBotPOC.Contracts.DTOs.Tenant;

namespace RestaurantBotPOC.Application.Validators.Tenant;

/// <summary>
/// Validation rules for updating a tenant.
/// </summary>
public class UpdateTenantValidator : AbstractValidator<UpdateTenantRequest>
{
    public UpdateTenantValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Tenant ID is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tenant name is required.")
            .MaximumLength(150).WithMessage("Tenant name cannot exceed 150 characters.");

        RuleFor(x => x.Slug)
            .NotEmpty().WithMessage("Tenant slug is required.")
            .MaximumLength(100).WithMessage("Tenant slug cannot exceed 100 characters.");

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
