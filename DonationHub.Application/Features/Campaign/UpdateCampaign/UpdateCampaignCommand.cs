using DonationHub.Application.Features.Campaign.GetCampaignById;
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Campaign.UpdateCampaign
{
    public sealed record UpdateCampaignCommand(Guid Id, UpdateCampaignRequestDTO RequestDTO)
        : IRequest<ResultValue<CampaignResponseDTO>>;
}
