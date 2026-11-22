
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Auth.AuthMe
{
    public sealed record AuthMeQuery : IRequest<ResultValue<UserProfileResponseDTO>>;
}
