using FluentValidation;

namespace DonationHub.Application.Features.Donation.CreateDonation
{
    public sealed class CreateDonationCommandValidator : AbstractValidator<CreateDonationCommand>
    {
        public CreateDonationCommandValidator()
        {
            RuleFor(command => command.CampaignId)
                .NotEmpty().WithMessage("The campaign id is required.");

            RuleFor(command => command.RequestDTO)
                .NotNull().WithMessage("The donation payload is required.");
        }
    }
}
