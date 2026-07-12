using FluentValidation;
using RestaurantBotPOC.Contracts.DTOs.Menu;

namespace RestaurantBotPOC.Application.Validators.Menu;

/// <summary>
/// Validation rules for updating a menu category.
/// </summary>
public class UpdateMenuCategoryValidator : AbstractValidator<UpdateMenuCategoryRequest>
{
    public UpdateMenuCategoryValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Category ID is required.");

        RuleFor(x => x.RestaurantId)
            .NotEmpty().WithMessage("Restaurant ID is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Category name is required.")
            .MaximumLength(100).WithMessage("Category name cannot exceed 100 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters.")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.DisplayOrder)
            .GreaterThanOrEqualTo(0).WithMessage("Display order must be a positive integer.");
    }
}
