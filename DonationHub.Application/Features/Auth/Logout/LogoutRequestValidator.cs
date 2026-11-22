using FluentValidation;


namespace DonationHub.Application.Features.Auth.Logout
{
    public sealed class LogoutRequestValidator : AbstractValidator<LogoutRequestDTO>
    {
        public LogoutRequestValidator()
        {
            RuleFor(request => request.RefreshToken)
                .NotEmpty().WithMessage("Refresh token is required.");
        }
    }
}
