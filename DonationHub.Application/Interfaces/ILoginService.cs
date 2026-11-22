
using DonationHub.Application.Features.Auth.Login;
using DonationHub.Domain.Common;

namespace DonationHub.Application.Interfaces
{
    public interface ILoginService
    {
        Task<ResultValue<LoginResponseDTO>> LoginAsync(
            LoginRequestDTO request,
            CancellationToken cancellationToken = default);

        Task<Result> LogoutAsync(string refreshToken,
                                              CancellationToken cancellationToken = default);
    }
}
