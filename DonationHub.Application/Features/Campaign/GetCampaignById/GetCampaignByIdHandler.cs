using DonationHub.Application.Interfaces;
using DonationHub.Application.Features.Campaign;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using DonationHub.Domain.Enums;
using MediatR;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;

namespace DonationHub.Application.Features.Campaign.GetCampaignById
{
    public class GetCampaignByIdHandler : IRequestHandler<GetCampaignByIdQuery, ResultValue<CampaignLocalizedResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;
        private readonly ICacheService cache;

        //. the endpoint is anonymous, so a public campaign is readable by anyone
        public GetCampaignByIdHandler(IUnitOfWork unitOfWork,
                                      TimeProvider timeProvider,
                                      ICacheService cache)
        {
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
            this.cache = cache;
        }

        public async Task<ResultValue<CampaignLocalizedResponseDTO>> Handle(GetCampaignByIdQuery request,
                                                                            CancellationToken cancellationToken)
        {
            var language = CampaignCacheKeys.Language(request.AcceptLanguage);
            var cacheKey = CampaignCacheKeys.Detail(request.Id, language);
            var cachedCampaign = await cache.GetAsync<CampaignLocalizedResponseDTO>(cacheKey, cancellationToken);
            if (cachedCampaign is not null)
                return Result.Success(cachedCampaign);

            var campaign = await unitOfWork.Repository<CampaignEntity>()
                                            .GetByIdAsyncWithTracking(
                                                campaign => campaign.Id == request.Id,
                                                CampaignResponseDTO.Projection, //. Selector  Expression<Func<CampaignEntity, CampaignResponseDTO>>
                                                cancellationToken);

            if (campaign is null)
                return Result.Failure<CampaignLocalizedResponseDTO>(CampaignErrorMessages.NotFound);

            campaign.WithMetrics(timeProvider.GetUtcNow().UtcDateTime);

            var response = CampaignLocalizedResponseDTO.From(campaign, request.AcceptLanguage);
            await cache.SetAsync(cacheKey, response, cancellationToken);
            return Result.Success(response);
        }
    }
}
