using FluentValidation;

namespace DonationHub.Application.Features.Campaign.DeleteCampaign
{
    public sealed class DeleteCampaignCommandValidator : AbstractValidator<DeleteCampaignCommand>
    {
        public DeleteCampaignCommandValidator()
        {
            RuleFor(command => command.Id)
                .NotEmpty().WithMessage("The campaign identifier is required.");
        }
    }
}
