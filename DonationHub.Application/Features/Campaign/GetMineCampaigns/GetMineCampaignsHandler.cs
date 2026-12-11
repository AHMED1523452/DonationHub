using DonationHub.Application.Features.Campaign.GetCampaignById;
using DonationHub.Application.Interfaces;
using DonationHub.Application.Patterns;
using MediatR;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;

namespace DonationHub.Application.Features.Campaign.GetMineCampaigns
{
    public class GetMineCampaignsHandler : IRequestHandler<GetMineCampaignsQuery, PaginatedResult<CampaignLocalizedResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;
        private readonly ICurrentUserService userService;
        private readonly IAppLocalizer localizer;
        private readonly ICacheService cache;

        public GetMineCampaignsHandler(IUnitOfWork unitOfWork,
                                       TimeProvider timeProvider,
                                       ICurrentUserService userService,
                                       IAppLocalizer localizer,
                                       ICacheService cache)
        {
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
            this.userService = userService;
            this.localizer = localizer;
            this.cache = cache;
        }

        public async Task<PaginatedResult<CampaignLocalizedResponseDTO>> Handle(GetMineCampaignsQuery request,
                                                                                CancellationToken cancellationToken)
        {
            if (request.Page < 1 || request.PageSize is < 1 or > 100)
                return InvalidPaging();

            //. the owner is taken from the token, never from the query string
            var ownerId = userService.GetCurrentUserService();
            var language = CampaignCacheKeys.Language(request.AcceptLanguage);
            var versionKey = CampaignCacheKeys.MineListVersion(ownerId);
            var version = await cache.GetAsync<string>(versionKey, cancellationToken);
            if (string.IsNullOrWhiteSpace(version))
            {
                version = Guid.NewGuid().ToString("N");
                await cache.SetAsync(versionKey, version, cancellationToken);
            }

            var resultKey = CampaignCacheKeys.MineList(version, ownerId, request.Page, request.PageSize, request.SearchTerm, language);
            var cached = await cache.GetAsync<PaginatedResult<CampaignLocalizedResponseDTO>>(resultKey, cancellationToken);
            if (cached is not null)
                return cached;

            //. the soft delete filter is applied by the entity configuration, so only live campaigns are returned
            var (items, totalCount) = await unitOfWork.Repository<CampaignEntity>()
                                                      .GetPagedAsync(
                                                          page: request.Page,
                                                          pageSize: request.PageSize,
                                                          predicate: campaign => campaign.OwnerId == ownerId,
                                                          selector: CampaignResponseDTO.Projection,
                                                          orderBy: nameof(CampaignEntity.CreatedAt),
                                                          orderByDescending: true,
                                                          searchTerm: request.SearchTerm,
                                                          cancellationToken: cancellationToken);

            var result = PaginatedResult<CampaignLocalizedResponseDTO>.Create(
                Localize(items, request.AcceptLanguage),
                totalCount,
                request.Page,
                request.PageSize,
                localizer.Get("YourCampaignsRetrievedSuccessfully"));
            await cache.SetAsync(resultKey, result, cancellationToken);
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
