using FluentValidation;

namespace DonationHub.Application.Features.Campaign.UpdateCampaign
{
    public sealed class UpdateCampaignCommandValidator : AbstractValidator<UpdateCampaignCommand>
    {
        public UpdateCampaignCommandValidator()
        {
            RuleFor(command => command.Id)
                .NotEmpty().WithMessage("The campaign identifier is required.");

            RuleFor(command => command.RequestDTO)
                .NotNull().WithMessage("The campaign payload is required.")
                .SetValidator(new UpdateCampaignRequestValidator());
        }
    }
}
