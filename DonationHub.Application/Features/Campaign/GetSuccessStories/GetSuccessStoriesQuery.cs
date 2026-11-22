using DonationHub.Application.Features.Campaign.GetCampaignById;
using DonationHub.Application.Patterns;
using MediatR;

namespace DonationHub.Application.Features.Campaign.GetSuccessStories
{
    public sealed record GetSuccessStoriesQuery(int Page = 1,
                                                 int PageSize = 10,
                                                 string? SearchTerm = null,
                                                 string? AcceptLanguage = null)
        : IRequest<PaginatedResult<CampaignLocalizedResponseDTO>>;
}
