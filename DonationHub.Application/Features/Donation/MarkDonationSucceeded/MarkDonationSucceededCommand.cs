using DonationHub.Application.Features.Donation.GetDonationById;
using DonationHub.Domain.Common;
using MediatR;

namespace DonationHub.Application.Features.Donation.MarkDonationSucceeded
{
    public sealed record MarkDonationSucceededCommand(Guid Id, string? AcceptLanguage = null)
        : IRequest<ResultValue<DonationResponseDTO>>;
}
