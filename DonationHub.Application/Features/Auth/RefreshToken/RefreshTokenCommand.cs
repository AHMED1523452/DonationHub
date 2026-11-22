
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Auth.RefreshToken
{
    public sealed record RefreshTokenCommand(RefreshTokenRequestDTO requestDTO) : IRequest<ResultValue<RefreshTokenRequestDTO>>;
}
