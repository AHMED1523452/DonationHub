using FluentValidation;

namespace DonationHub.Application.Features.Category.GetCategoryById
{
    public sealed class GetCategoryByIdQueryValidator : AbstractValidator<GetCategoryByIdQuery>
    {
        public GetCategoryByIdQueryValidator()
        {
            RuleFor(query => query.Id)
                .NotEmpty().WithMessage("The category identifier is required.");
        }
    }
}
