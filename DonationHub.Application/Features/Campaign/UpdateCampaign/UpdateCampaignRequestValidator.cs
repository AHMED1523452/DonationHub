using FluentValidation;

namespace DonationHub.Application.Features.Campaign.UpdateCampaign
{
    public sealed class UpdateCampaignRequestValidator : AbstractValidator<UpdateCampaignRequestDTO>
    {
        public UpdateCampaignRequestValidator()
        {
            RuleFor(request => request.TitleAr)
                .NotEmpty().WithMessage("The Arabic title is required.")
                .MaximumLength(200).WithMessage("The Arabic title must not exceed 200 characters.");

            RuleFor(request => request.TitleEn)
                .NotEmpty().WithMessage("The English title is required.")
                .MaximumLength(200).WithMessage("The English title must not exceed 200 characters.");

            RuleFor(request => request.DescriptionAr)
                .MaximumLength(4000).WithMessage("The Arabic description must not exceed 4000 characters.");

            RuleFor(request => request.DescriptionEn)
                .MaximumLength(4000).WithMessage("The English description must not exceed 4000 characters.");

            RuleFor(request => request.BannerName)
                .MaximumLength(255).WithMessage("The banner name must not exceed 255 characters.");

            RuleFor(request => request.GoalAmount)
                .GreaterThan(0).WithMessage("The goal amount must be greater than zero.");

            RuleFor(request => request.Currency)
                .IsInEnum().WithMessage("The currency is not supported.");

            //. the past end date is returned by the handler as Campaign.EndDateInPast

            RuleFor(request => request.CategoryId)
                .NotEmpty().WithMessage("The category identifier is required.");

            //.  without the last RowVersion the edit can't be checked
            RuleFor(request => request.RowVersion)
                .NotEmpty().WithMessage("The campaign row version is required.");
        }
    }
}
