using FluentValidation;

namespace DonationHub.Application.Features.Campaign.CreateCampaign
{
    public sealed class CreateCampaignCommandValidator : AbstractValidator<CreateCampaignCommand>
    {
        public CreateCampaignCommandValidator()
        {
            RuleFor(command => command.RequestDTO)
                .NotNull().WithMessage("The campaign payload is required.")
                .SetValidator(new CreateCampaignRequestValidator());
        }
    }
}
