using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Auth.Logout
{
    public class LogoutHandler(ILoginService service) : IRequestHandler<LogoutCommand, Result>
    {
        public Task<Result> Handle(LogoutCommand request, CancellationToken cancellationToken)
            => service.LogoutAsync(request.requestDTO.RefreshToken,cancellationToken);
    }
}
