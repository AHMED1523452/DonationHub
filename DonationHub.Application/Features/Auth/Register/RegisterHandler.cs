
using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Auth.Register
{
    public class RegisterHandler : IRequestHandler<RegisterCommand, ResultValue<RegisterResponseDTO>>
    {
        private readonly IRegisterService registerService;

        public RegisterHandler(IRegisterService registerService)
        {
            this.registerService = registerService;
        }

        public Task<ResultValue<RegisterResponseDTO>> Handle(
            RegisterCommand request,
            CancellationToken cancellationToken)
        {
            return registerService.RegisterDonorAsync(request.requestDTO, cancellationToken);
        }
    }
}
