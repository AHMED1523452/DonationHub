using DonationHub.Application.Features.Donation.GetDonationById;
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Donation.CreateDonation
{
    public sealed record CreateDonationCommand(Guid CampaignId,
                                               CreateDonationRequestDTO RequestDTO,
                                               string? AcceptLanguage = null)
        : IRequest<ResultValue<DonationResponseDTO>>;
}
