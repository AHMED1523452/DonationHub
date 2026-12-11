using DonationHub.Application.Features.Donation.GetDonationById;
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Donation.GetDonationById
{
    public sealed record GetDonationByIdQuery(Guid Id, string? AcceptLanguage = null)
        : IRequest<ResultValue<DonationResponseDTO>>;
}
