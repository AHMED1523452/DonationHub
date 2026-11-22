using DonationHub.Application.Features.Auth.CreateAdminOrStaff;
using DonationHub.Domain.Common;

namespace DonationHub.Application.Interfaces
{
    public interface ICreateAdminOrStaffService
    {
        Task<ResultValue<CreateAdminOrStaffResponseDTO>> CreateAsync(
            CreateAdminOrStaffCommand command,
            CancellationToken cancellationToken = default);
    }
}
