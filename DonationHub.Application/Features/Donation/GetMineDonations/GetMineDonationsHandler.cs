using DonationHub.Application.Features.Donation.GetDonationById;
using DonationHub.Application.Features.Campaign;
using DonationHub.Application.Interfaces;
using DonationHub.Application.Patterns;
using MediatR;
using DonationEntity = DonationHub.Domain.Entities.Donation;

namespace DonationHub.Application.Features.Donation.GetMineDonations
{
    public class GetMineDonationsHandler : IRequestHandler<GetMineDonationsQuery, PaginatedResult<DonationResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly ICurrentUserService userService;
        private readonly IAppLocalizer localizer;
        private readonly ICacheService cache;

        public GetMineDonationsHandler(IUnitOfWork unitOfWork,
                                       ICurrentUserService userService,
                                       IAppLocalizer localizer,
                                       ICacheService cache)
        {
            this.unitOfWork = unitOfWork;
            this.userService = userService;
            this.localizer = localizer;
            this.cache = cache;
        }

        public async Task<PaginatedResult<DonationResponseDTO>> Handle(GetMineDonationsQuery request,
                                                                       CancellationToken cancellationToken)
        {
            if (request.Page < 1 || request.PageSize is < 1 or > 100)
                return InvalidPaging();

            var donorId = userService.GetCurrentUserService();

            var language = CampaignCacheKeys.Language(request.AcceptLanguage);
            var versionKey = DonationCacheKeys.MineListVersion(donorId);
            var version = await cache.GetAsync<string>(versionKey, cancellationToken);
            if (string.IsNullOrWhiteSpace(version))
            {
                version = Guid.NewGuid().ToString("N");
                await cache.SetAsync(versionKey, version, cancellationToken);
            }

            var resultKey = DonationCacheKeys.MineList(version, donorId, request.Page, request.PageSize, language);
            var cached = await cache.GetAsync<PaginatedResult<DonationResponseDTO>>(resultKey, cancellationToken);
            if (cached is not null)
                return cached;

            var (items, totalCount) = await unitOfWork.Repository<DonationEntity>()
                                                      .GetPagedAsync(
                                                          page: request.Page,
                                                          pageSize: request.PageSize,
                                                          predicate: donation => donation.CreatedByUserId == donorId,
                                                          selector: DonationResponseDTO.Projection,
                                                          orderBy: nameof(DonationEntity.CreatedAt),
                                                          orderByDescending: true,
                                                          cancellationToken: cancellationToken);

            var result = PaginatedResult<DonationResponseDTO>.Create(
                items.Select(donation => donation
                                                .WithLanguage(request.AcceptLanguage))
                        .ToList(),
                totalCount,
                request.Page,
                request.PageSize,
                localizer.Get("YourDonationsRetrievedSuccessfully"));
            await cache.SetAsync(resultKey, result, cancellationToken);
            return result;
        }

        private PaginatedResult<DonationResponseDTO> InvalidPaging()
            => new()
            {
                IsSuccess = false,
                Message = localizer.Get("InvalidPagination")
            };
    }
}
