using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Auth.Login
{
    public class LoginHandler : IRequestHandler<LoginCommand, ResultValue<LoginResponseDTO>>
    {
        private readonly ILoginService service;

        public LoginHandler(ILoginService service)
        {
            this.service = service;
        }

        public Task<ResultValue<LoginResponseDTO>> Handle(LoginCommand request, CancellationToken cancellationToken)
            => service.LoginAsync(request.requestDTO, cancellationToken);
    }
}
