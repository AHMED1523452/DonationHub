using DonationHub.Application.Features.Campaign.GetCampaignById;
using DonationHub.Application.Features.Campaign;
using DonationHub.Application.Interfaces;
using DonationHub.Application.Patterns;
using DonationHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;

namespace DonationHub.Application.Features.Campaign.GetCampaigns
{
    public class GetCampaignsHandler : IRequestHandler<GetCampaignsQuery, PaginatedResult<CampaignLocalizedResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;
        private readonly ICacheService cache;
        private readonly IAppLocalizer localizer;
        public GetCampaignsHandler(IUnitOfWork unitOfWork,
                                   TimeProvider timeProvider,
                                   ICacheService cache,
                                   IAppLocalizer localizer)
        {
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
            this.cache = cache;
            this.localizer = localizer;
        }

        public async Task<PaginatedResult<CampaignLocalizedResponseDTO>> Handle(GetCampaignsQuery request,
                                                                                CancellationToken cancellationToken)
        {
            if (request.Page < 1 || request.PageSize is < 1 or > 100)
                return InvalidPaging();

            var language = CampaignCacheKeys.Language(request.AcceptLanguage);
            var version = await cache.GetAsync<string>(CampaignCacheKeys.ListVersion, cancellationToken);
            if (version is null)
            {
                version = Guid.NewGuid().ToString("N");
                await cache.SetAsync(CampaignCacheKeys.ListVersion, version, cancellationToken);
            }

            var cacheKey = CampaignCacheKeys.List(version, request.Page, request.PageSize, request.SearchTerm, language);
            var cachedResult = await cache.GetAsync<PaginatedResult<CampaignLocalizedResponseDTO>>(cacheKey, cancellationToken);
            if (cachedResult is not null)
                return cachedResult;

            //. the public list only shows active campaigns
            var activeStatus = CampaignStatus.Active.ToString();

            //. will return items and total count to be used in the response DTO
            var (items, totalCount) = await unitOfWork.Repository<CampaignEntity>()
                                                      .GetPagedAsync(
                                                          page: request.Page,
                                                          pageSize: request.PageSize,
                                                          predicate: campaign => campaign.Status == activeStatus,
                                                          selector: CampaignResponseDTO.Projection,
                                                          orderBy: nameof(CampaignEntity.CreatedAt), //.must be string but used to avoid the mistakes
                                                          orderByDescending: true,
                                                          searchTerm: request.SearchTerm,
                                                          cancellationToken: cancellationToken);

            var result = PaginatedResult<CampaignLocalizedResponseDTO>.Create(
                Localize(items, request.AcceptLanguage),
                totalCount,
                request.Page,
                request.PageSize,
                localizer.Get("CampaignsRetrievedSuccessfully"));
            await cache.SetAsync(cacheKey, result, cancellationToken);
            return result;
        }

        private List<CampaignLocalizedResponseDTO> Localize(IEnumerable<CampaignResponseDTO> campaigns,
                                                            string? acceptLanguage)
        {
            var utcNow = timeProvider.GetUtcNow().UtcDateTime;

            return campaigns
                .Select(campaign => CampaignLocalizedResponseDTO.From(campaign.WithMetrics(utcNow), acceptLanguage))
                .ToList();
        }

        private PaginatedResult<CampaignLocalizedResponseDTO> InvalidPaging()
            => new()
            {
                IsSuccess = false,
                Message = localizer.Get("InvalidPagination")
            };
    }
}
