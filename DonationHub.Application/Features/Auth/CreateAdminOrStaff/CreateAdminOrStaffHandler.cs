
using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Auth.CreateAdminOrStaff
{
    public class CreateAdminOrStaffHandler
        : IRequestHandler<CreateAdminOrStaffCommand, ResultValue<CreateAdminOrStaffResponseDTO>>
    {
        private readonly ICreateAdminOrStaffService createAdminOrStaffService;

        public CreateAdminOrStaffHandler(ICreateAdminOrStaffService createAdminOrStaffService)
        {
            this.createAdminOrStaffService = createAdminOrStaffService;
        }

        public Task<ResultValue<CreateAdminOrStaffResponseDTO>> Handle(
            CreateAdminOrStaffCommand request,
            CancellationToken cancellationToken)
        {
            return createAdminOrStaffService.CreateAsync(request, cancellationToken);
        }
    }
}
