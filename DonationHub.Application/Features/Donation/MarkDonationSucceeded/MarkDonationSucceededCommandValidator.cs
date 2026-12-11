using FluentValidation;

namespace DonationHub.Application.Features.Donation.MarkDonationSucceeded
{
    public sealed class MarkDonationSucceededCommandValidator : AbstractValidator<MarkDonationSucceededCommand>
    {
        public MarkDonationSucceededCommandValidator()
        {
            RuleFor(command => command.Id)
                .NotEmpty().WithMessage("The donation id is required.");
        }
    }
}
