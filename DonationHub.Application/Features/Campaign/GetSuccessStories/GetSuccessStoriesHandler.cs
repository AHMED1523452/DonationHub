using DonationHub.Application.Features.Campaign.GetCampaignById;
using DonationHub.Application.Interfaces;
using DonationHub.Application.Patterns;
using DonationHub.Domain.Enums;
using MediatR;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;

namespace DonationHub.Application.Features.Campaign.GetSuccessStories
{
    public class GetSuccessStoriesHandler : IRequestHandler<GetSuccessStoriesQuery, PaginatedResult<CampaignLocalizedResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;
        private readonly IAppLocalizer localizer;

        public GetSuccessStoriesHandler(IUnitOfWork unitOfWork,
                                        TimeProvider timeProvider,
                                        IAppLocalizer localizer)
        {
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
            this.localizer = localizer;
        }

        public async Task<PaginatedResult<CampaignLocalizedResponseDTO>> Handle(GetSuccessStoriesQuery request,
                                                                                CancellationToken cancellationToken)
        {
            if (request.Page < 1 || request.PageSize is < 1 or > 100)
                return InvalidPaging();

            //. the value is computed before the query so EF can translate the comparison
            var completedStatus = CampaignStatus.Completed.ToString();

            var (items, totalCount) = await unitOfWork.Repository<CampaignEntity>()
                                                      .GetPagedAsync(
                                                          page: request.Page,
                                                          pageSize: request.PageSize,
                                                          predicate: campaign => campaign.Status == completedStatus,
                                                          selector: CampaignResponseDTO.Projection,
                                                          orderBy: nameof(CampaignEntity.CreatedAt),
                                                          orderByDescending: true,
                                                          searchTerm: request.SearchTerm,
                                                          cancellationToken: cancellationToken);

            return PaginatedResult<CampaignLocalizedResponseDTO>.Create(
                Localize(items, request.AcceptLanguage),
                totalCount,
                request.Page,
                request.PageSize,
                localizer.Get("SuccessStoriesRetrievedSuccessfully"));
        }

        //. Another mapping to the Campaign Localized Response DTO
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
