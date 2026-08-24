using FluentValidation;
using Modules.Restaurant.Contracts.DTOs.Order;

namespace Modules.Restaurant.Application.Validators.Order;

public class ReportIssueRequestValidator : AbstractValidator<ReportIssueRequest>
{
    public ReportIssueRequestValidator()
    {
        RuleFor(x => x.OrderId)
            .NotEmpty().WithMessage("OrderId is required.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Phone number is required.")
            .MaximumLength(20).WithMessage("Phone number cannot exceed 20 characters.")
            .Matches(@"^\+?[1-9]\d{1,14}$|^[0-9\-+\s()]{7,20}$").WithMessage("Invalid phone number format.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Issue description is required.")
            .MaximumLength(2000).WithMessage("Description cannot exceed 2000 characters.");
    }
}
