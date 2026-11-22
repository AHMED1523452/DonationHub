
using DonationHub.Application.Features.Auth.RefreshToken;
using DonationHub.Domain.Common;

namespace DonationHub.Application.Interfaces
{
    public interface IRefreshTokenService
    {
        Task<ResultValue<RefreshTokenRequestDTO>> RefreshTokenAsync(
            RefreshTokenRequestDTO request,
            CancellationToken cancellationToken);
    }
}
