using DonationHub.Application.Features.Campaign.GetCampaignById;
using DonationHub.Application.Patterns;
using MediatR;

namespace DonationHub.Application.Features.Campaign.GetMineCampaigns
{
    //. the same paged envelope as the public list, but scoped to the caller
    public sealed record GetMineCampaignsQuery(int Page = 1,
                                               int PageSize = 10,
                                               string? SearchTerm = null,
                                               string? AcceptLanguage = null)
        : IRequest<PaginatedResult<CampaignLocalizedResponseDTO>>;
}
