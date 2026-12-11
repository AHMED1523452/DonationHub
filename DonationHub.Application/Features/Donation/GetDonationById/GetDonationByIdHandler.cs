using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using DonationHub.Domain.Enums;
using MediatR;
using DonationEntity = DonationHub.Domain.Entities.Donation;

namespace DonationHub.Application.Features.Donation.GetDonationById
{
    public class GetDonationByIdHandler : IRequestHandler<GetDonationByIdQuery, ResultValue<DonationResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly ICurrentUserService userService;

        public GetDonationByIdHandler(IUnitOfWork unitOfWork, ICurrentUserService userService)
        {
            this.unitOfWork = unitOfWork;
            this.userService = userService;
        }

        public async Task<ResultValue<DonationResponseDTO>> Handle(GetDonationByIdQuery request,
                                                                   CancellationToken cancellationToken)
        {
            var currentUserId = userService.GetCurrentUserService();
            var isAdmin = userService.User.IsInRole(Roles.Admin.ToString());

            var donation = await unitOfWork.Repository<DonationEntity>()
                                            .GetByIdAsyncWithTracking(
                                                donation => donation.Id == request.Id
                                                            && (isAdmin || donation.CreatedByUserId == currentUserId),
                                                DonationResponseDTO.Projection,
                                                cancellationToken);

            if (donation is null)
                return Result.Failure<DonationResponseDTO>(DonationErrorMessages.NotFound);

            return Result.Success(donation.WithLanguage(request.AcceptLanguage));
        }
    }
}
