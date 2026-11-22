using FluentValidation;

namespace DonationHub.Application.Features.Category.DeleteCategory
{
    public sealed class DeleteCategoryCommandValidator : AbstractValidator<DeleteCategoryCommand>
    {
        public DeleteCategoryCommandValidator()
        {
            RuleFor(command => command.Id)
                .NotEmpty().WithMessage("The category identifier is required.");
        }
    }
}
