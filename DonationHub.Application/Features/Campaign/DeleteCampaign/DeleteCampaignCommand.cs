using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Campaign.DeleteCampaign
{
    public sealed record DeleteCampaignCommand(Guid Id) : IRequest<ResultValue<string>>;
}
