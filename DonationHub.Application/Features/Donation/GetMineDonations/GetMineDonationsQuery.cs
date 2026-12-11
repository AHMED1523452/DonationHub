using DonationHub.Application.Features.Donation.GetDonationById;
using DonationHub.Application.Patterns;
using MediatR;

namespace DonationHub.Application.Features.Donation.GetMineDonations
{
    public sealed record GetMineDonationsQuery(int Page = 1,
                                               int PageSize = 10,
                                               string? AcceptLanguage = null)
        : IRequest<PaginatedResult<DonationResponseDTO>>;
}
