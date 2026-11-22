using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Campaign.GetCampaignById
{
    public sealed record GetCampaignByIdQuery(Guid Id, string? AcceptLanguage = null)
        : IRequest<ResultValue<CampaignLocalizedResponseDTO>>;
}
