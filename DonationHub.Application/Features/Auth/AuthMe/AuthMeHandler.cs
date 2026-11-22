using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Auth.AuthMe
{
    public class AuthMeHandler : IRequestHandler<AuthMeQuery, ResultValue<UserProfileResponseDTO>>
    {
        private readonly IAuthMeService service;

        public AuthMeHandler(IAuthMeService service)
        {
            this.service = service;
        }
        public async Task<ResultValue<UserProfileResponseDTO>> Handle(AuthMeQuery request, CancellationToken cancellationToken)
            => await service.Profile(cancellationToken);
    }
}
