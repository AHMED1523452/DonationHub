using DonationHub.Domain.Common;
using MediatR;
namespace DonationHub.Application.Features.Auth.Login
{
    public sealed record LoginCommand(LoginRequestDTO requestDTO) : IRequest<ResultValue<LoginResponseDTO>>;
}
