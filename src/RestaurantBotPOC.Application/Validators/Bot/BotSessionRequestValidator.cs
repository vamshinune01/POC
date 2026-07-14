using FluentValidation;
using RestaurantBotPOC.Contracts.DTOs.Bot;
using RestaurantBotPOC.Domain.Enums;

namespace RestaurantBotPOC.Application.Validators.Bot;

/// <summary>
/// Validates request to start a bot session.
/// </summary>
public class BotSessionRequestValidator : AbstractValidator<BotSessionRequest>
{
    public BotSessionRequestValidator()
    {
        RuleFor(x => x.RestaurantId)
            .NotEmpty()
            .When(x => string.IsNullOrWhiteSpace(x.DialedPhoneNumber))
            .WithMessage("Restaurant ID is required when Dialed Phone Number is not provided.");

        RuleFor(x => x.DialedPhoneNumber)
            .NotEmpty()
            .When(x => !x.RestaurantId.HasValue)
            .WithMessage("Dialed Phone Number is required when Restaurant ID is not provided.");

        RuleFor(x => x.PhoneNumber)
            .NotEmpty().WithMessage("Phone number is required.")
            .MaximumLength(20).WithMessage("Phone number cannot exceed 20 characters.")
            .Matches(@"^\+?[1-9]\d{1,14}$|^[0-9\-+\s()]{7,20}$").WithMessage("Invalid phone number format.");

        RuleFor(x => x.Channel)
            .NotEmpty().WithMessage("Channel is required.")
            .Must(channel => Enum.TryParse<Channel>(channel, true, out _))
            .WithMessage("Invalid channel. Supported channels are Chat, Voice, WhatsApp.");
    }
}
