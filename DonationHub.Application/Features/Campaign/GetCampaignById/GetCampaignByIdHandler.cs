using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using MediatR;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;

namespace DonationHub.Application.Features.Campaign.GetCampaignById
{
    public class GetCampaignByIdHandler : IRequestHandler<GetCampaignByIdQuery, ResultValue<CampaignLocalizedResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;

        public GetCampaignByIdHandler(IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
        }

        public async Task<ResultValue<CampaignLocalizedResponseDTO>> Handle(GetCampaignByIdQuery request,
                                                                            CancellationToken cancellationToken)
        {
            var campaign = await unitOfWork.Repository<CampaignEntity>()
                                            .GetByIdAsyncWithTracking(
                                                campaign => campaign.Id == request.Id,
                                                CampaignResponseDTO.Projection, //. Selector  Expression<Func<CampaignEntity, CampaignResponseDTO>>
                                                cancellationToken);

            if (campaign is null)
                return Result.Failure<CampaignLocalizedResponseDTO>(CampaignErrorMessages.NotFound);

            campaign.WithMetrics(timeProvider.GetUtcNow().UtcDateTime);

            return Result.Success(CampaignLocalizedResponseDTO.From(campaign, request.AcceptLanguage));
        }
    }
}
