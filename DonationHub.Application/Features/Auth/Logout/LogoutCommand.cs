using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Auth.Logout
{
    //. Logout doesn't return a value, so the non generic Result is used
    public sealed record LogoutCommand(LogoutRequestDTO requestDTO) : IRequest<Result>;
}
