
using DonationHub.Domain.Common;
using DonationHub.Domain.Enums;
using MediatR;

namespace DonationHub.Application.Features.Auth.CreateAdminOrStaff
{
    public class CreateAdminOrStaffCommand : IRequest<ResultValue<CreateAdminOrStaffResponseDTO>>
    {
        public string UserName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
        public Roles Role { get; set; } = Roles.Donor;
        public PreferredLanguage? PreferredLanguage { get; set; } = Domain.Enums.PreferredLanguage.en;
    }
}
