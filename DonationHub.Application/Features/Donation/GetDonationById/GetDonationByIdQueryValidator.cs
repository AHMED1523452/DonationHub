using FluentValidation;

namespace DonationHub.Application.Features.Donation.GetDonationById
{
    public sealed class GetDonationByIdQueryValidator : AbstractValidator<GetDonationByIdQuery>
    {
        public GetDonationByIdQueryValidator()
        {
            RuleFor(query => query.Id)
                .NotEmpty().WithMessage("The donation id is required.");
        }
    }
}
