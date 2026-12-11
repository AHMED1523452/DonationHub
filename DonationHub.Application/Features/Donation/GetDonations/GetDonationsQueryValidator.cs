using DonationHub.Domain.Enums;
using FluentValidation;

namespace DonationHub.Application.Features.Donation.GetDonations
{
    public sealed class GetDonationsQueryValidator : AbstractValidator<GetDonationsQuery>
    {
        public GetDonationsQueryValidator()
        {
            RuleFor(query => query.Page)
                .GreaterThan(0).WithMessage("The page number must be greater than zero.");

            RuleFor(query => query.PageSize)
                .InclusiveBetween(1, 100).WithMessage("The page size must be between 1 and 100.");

            RuleFor(query => query.Status)
                .Must(BeAKnownStatus)
                .When(query => !string.IsNullOrWhiteSpace(query.Status))
                .WithMessage("The status filter is not a valid donation status.");

            RuleFor(query => query.From)
                .Must((query, from) => !from.HasValue || !query.To.HasValue || from <= query.To)
                .WithMessage("The from date must be before the to date.");
        }

        private static bool BeAKnownStatus(string? status)
            => Enum.TryParse<DonationStatus>(status, true, out _);
    }
}
