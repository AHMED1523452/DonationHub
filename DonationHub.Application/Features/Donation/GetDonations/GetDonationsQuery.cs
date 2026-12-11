using DonationHub.Application.Features.Donation.GetDonationById;
using DonationHub.Application.Patterns;
using MediatR;

namespace DonationHub.Application.Features.Donation.GetDonations
{
    public sealed record GetDonationsQuery(int Page = 1,
                                           int PageSize = 10,
                                           string? Status = null,
                                           Guid? CampaignId = null,
                                           Guid? DonorId = null,
                                           DateTime? From = null,
                                           DateTime? To = null,
                                           string? AcceptLanguage = null)
        : IRequest<PaginatedResult<DonationResponseDTO>>;
}
