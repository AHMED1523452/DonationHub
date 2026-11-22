using DonationHub.Application.Features.Campaign.GetCampaignById;
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Campaign.CreateCampaign
{
    public sealed record CreateCampaignCommand(CreateCampaignRequestDTO RequestDTO)
        : IRequest<ResultValue<CampaignResponseDTO>>;
}
