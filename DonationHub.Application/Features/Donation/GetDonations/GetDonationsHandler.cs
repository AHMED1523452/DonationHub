using DonationHub.Application.Features.Donation.GetDonationById;
using DonationHub.Application.Interfaces;
using DonationHub.Application.Patterns;
using MediatR;
using System.Linq.Expressions;
using DonationEntity = DonationHub.Domain.Entities.Donation;

namespace DonationHub.Application.Features.Donation.GetDonations
{
    public class GetDonationsHandler : IRequestHandler<GetDonationsQuery, PaginatedResult<DonationResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly IAppLocalizer localizer;

        public GetDonationsHandler(IUnitOfWork unitOfWork, IAppLocalizer localizer)
        {
            this.unitOfWork = unitOfWork;
            this.localizer = localizer;
        }

        public async Task<PaginatedResult<DonationResponseDTO>> Handle(GetDonationsQuery request,
                                                                       CancellationToken cancellationToken)
        {
            if (request.Page < 1 || request.PageSize is < 1 or > 100)
                return InvalidPaging();

            var status = string.IsNullOrWhiteSpace(request.Status) ? null : request.Status.Trim();
            var campaignId = request.CampaignId;
            var donorId = request.DonorId;
            DateTimeOffset? from = request.From;
            DateTimeOffset? to = request.To;

            Expression<Func<DonationEntity, bool>> predicate = donation =>
                (status == null || donation.Status == status)
                && (campaignId == null || donation.CampaignId == campaignId)
                && (donorId == null || donation.CreatedByUserId == donorId)
                && (from == null || donation.CreatedAt >= from)
                && (to == null || donation.CreatedAt <= to);

            var (items, totalCount) = await unitOfWork.Repository<DonationEntity>()
                                                      .GetPagedAsync(
                                                          page: request.Page,
                                                          pageSize: request.PageSize,
                                                          predicate: predicate,
                                                          selector: DonationResponseDTO.Projection,
                                                          orderBy: nameof(DonationEntity.CreatedAt),
                                                          orderByDescending: true,
                                                          cancellationToken: cancellationToken);

            return PaginatedResult<DonationResponseDTO>.Create(
                items.Select(donation => donation.WithLanguage(request.AcceptLanguage)).ToList(),
                totalCount,
                request.Page,
                request.PageSize,
                localizer.Get("DonationsRetrievedSuccessfully"));
        }

        private PaginatedResult<DonationResponseDTO> InvalidPaging()
            => new()
            {
                IsSuccess = false,
                Message = localizer.Get("InvalidPagination")
            };
    }
}
