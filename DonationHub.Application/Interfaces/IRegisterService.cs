
using DonationHub.Application.Features.Auth.Register;
using DonationHub.Domain.Common;

namespace DonationHub.Application.Interfaces
{
    public interface IRegisterService
    {
        Task<ResultValue<RegisterResponseDTO>> RegisterDonorAsync(
            RegisterRequestDTO request,
            CancellationToken cancellationToken = default);
    }
}
