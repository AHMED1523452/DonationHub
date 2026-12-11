using FluentValidation;

namespace DonationHub.Application.Features.Donation.GetMineDonations
{
    public sealed class GetMineDonationsQueryValidator : AbstractValidator<GetMineDonationsQuery>
    {
        public GetMineDonationsQueryValidator()
        {
            RuleFor(query => query.Page)
                .GreaterThan(0).WithMessage("The page number must be greater than zero.");

            RuleFor(query => query.PageSize)
                .InclusiveBetween(1, 100).WithMessage("The page size must be between 1 and 100.");
        }
    }
}
