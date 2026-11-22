using FluentValidation;

namespace DonationHub.Application.Features.Campaign.GetCampaignById
{
    public sealed class GetCampaignByIdQueryValidator : AbstractValidator<GetCampaignByIdQuery>
    {
        public GetCampaignByIdQueryValidator()
        {
            RuleFor(query => query.Id)
                .NotEmpty().WithMessage("The campaign identifier is required.");
        }
    }
}
