using DonationHub.Application.Features.Campaign.GetCampaignById;
using DonationHub.Application.Interfaces;
using DonationHub.Application.Patterns;
using DonationHub.Domain.Enums;
using MediatR;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;

namespace DonationHub.Application.Features.Campaign.GetCampaigns
{
    public class GetCampaignsHandler : IRequestHandler<GetCampaignsQuery, PaginatedResult<CampaignLocalizedResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;

        public GetCampaignsHandler(IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
        }

        public async Task<PaginatedResult<CampaignLocalizedResponseDTO>> Handle(GetCampaignsQuery request,
                                                                                CancellationToken cancellationToken)
        {
            if (request.Page < 1 || request.PageSize is < 1 or > 100)
                return InvalidPaging();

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

            return PaginatedResult<CampaignLocalizedResponseDTO>.Create(
                Localize(items, request.AcceptLanguage),
                totalCount,
                request.Page,
                request.PageSize,
                "Campaigns retrieved successfully.");
        }

        private List<CampaignLocalizedResponseDTO> Localize(IEnumerable<CampaignResponseDTO> campaigns,
                                                            string? acceptLanguage)
        {
            var utcNow = timeProvider.GetUtcNow().UtcDateTime;

            return campaigns
                .Select(campaign => CampaignLocalizedResponseDTO.From(campaign.WithMetrics(utcNow), acceptLanguage))
                .ToList();
        }

        private static PaginatedResult<CampaignLocalizedResponseDTO> InvalidPaging()
            => new()
            {
                IsSuccess = false,
                Message = "The page number must be greater than zero and the page size must be between 1 and 100."
            };
    }
}
