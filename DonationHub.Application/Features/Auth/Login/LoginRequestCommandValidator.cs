using FluentValidation;

namespace DonationHub.Application.Features.Auth.Login
{
    public sealed class LoginRequestCommandValidator : AbstractValidator<LoginCommand>
    {
        public LoginRequestCommandValidator()
        {
            RuleFor(request => request.requestDTO.Email)
                .NotEmpty().WithMessage("Email is required.")
                .EmailAddress().WithMessage("Email format is not valid.")
                .MaximumLength(256).WithMessage("Email must not exceed 256 characters.");

            RuleFor(request => request.requestDTO.Password)
                .NotEmpty().WithMessage("Password is required.");
        }
    }
}
