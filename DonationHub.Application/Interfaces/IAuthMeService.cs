
using DonationHub.Application.Features.Auth.AuthMe;
using DonationHub.Domain.Common;

namespace DonationHub.Application.Interfaces
{
    public interface IAuthMeService
    {
        Task<ResultValue<UserProfileResponseDTO>> Profile(CancellationToken cancellationToken = default);
    }
}
