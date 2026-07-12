using FluentValidation;
using RestaurantBotPOC.Contracts.DTOs.Menu;

namespace RestaurantBotPOC.Application.Validators.Menu;

/// <summary>
/// Validation rules for updating a menu item.
/// </summary>
public class UpdateMenuItemValidator : AbstractValidator<UpdateMenuItemRequest>
{
    public UpdateMenuItemValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Menu item ID is required.");

        RuleFor(x => x.RestaurantId)
            .NotEmpty().WithMessage("Restaurant ID is required.");

        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("Category ID is required.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Menu item name is required.")
            .MaximumLength(150).WithMessage("Menu item name cannot exceed 150 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description cannot exceed 1000 characters.")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.ShortDescription)
            .MaximumLength(250).WithMessage("Short description cannot exceed 250 characters.")
            .When(x => !string.IsNullOrEmpty(x.ShortDescription));

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than zero.");

        RuleFor(x => x.PreparationTimeMinutes)
            .GreaterThan(0).WithMessage("Preparation time must be greater than zero.");

        RuleFor(x => x.ImageUrl)
            .MaximumLength(500).WithMessage("Image URL cannot exceed 500 characters.")
            .When(x => !string.IsNullOrEmpty(x.ImageUrl));

        RuleFor(x => x.Calories)
            .GreaterThanOrEqualTo(0).WithMessage("Calories must be a positive integer.")
            .When(x => x.Calories.HasValue);

        RuleFor(x => x.DisplayOrder)
            .GreaterThanOrEqualTo(0).WithMessage("Display order must be a positive integer.");
    }
}
