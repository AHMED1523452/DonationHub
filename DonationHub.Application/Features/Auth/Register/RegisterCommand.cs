using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Auth.Register
{
    public sealed record RegisterCommand(RegisterRequestDTO requestDTO) : IRequest<ResultValue<RegisterResponseDTO>>;
}
