
using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Auth.RefreshToken
{
    public class RefrehTokenHandler : IRequestHandler<RefreshTokenCommand, ResultValue<RefreshTokenRequestDTO>>
    {
        private readonly IRefreshTokenService service;

        public RefrehTokenHandler(IRefreshTokenService service)
        {
            this.service = service;
        }

        public Task<ResultValue<RefreshTokenRequestDTO>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
            => service.RefreshTokenAsync(request.requestDTO, cancellationToken);
    }
}
