using DonationHub.Application.Features.Category.GetCategoryById;
using DonationHub.Application.Interfaces;
using DonationHub.Application.Patterns;
using MediatR;
using CategoryEntity = DonationHub.Domain.Entities.Category;

namespace DonationHub.Application.Features.Category.GetCategories
{
    public class GetCategoriesHandler : IRequestHandler<GetCategoriesQuery, PaginatedResult<CategoryResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly IAppLocalizer localizer;

        public GetCategoriesHandler(IUnitOfWork unitOfWork, IAppLocalizer localizer)
        {
            this.unitOfWork = unitOfWork;
            this.localizer = localizer;
        }

        public async Task<PaginatedResult<CategoryResponseDTO>> Handle(GetCategoriesQuery request,
                                                                       CancellationToken cancellationToken)
        {
            var repository = unitOfWork.Repository<CategoryEntity>();

            var (items, totalCount) = await repository.GetPagedAsync<CategoryResponseDTO>(
                page: request.Page,
                pageSize: request.PageSize,
                predicate: null,
                selector: category => new CategoryResponseDTO
                {
                    Id = category.Id,
                    NameAr = category.NameAr,
                    NameEn = category.NameEn,
                    DescriptionAr = category.DescriptionAr,
                    DescriptionEn = category.DescriptionEn,
                    IsActive = category.IsActive,
                    CampaignsCount = category.Campaigns.Count,
                    CreatedAt = category.CreatedAt
                },
                orderBy: nameof(CategoryEntity.NameEn),
                orderByDescending: false,
                searchTerm: request.SearchTerm,
                cancellationToken: cancellationToken);

            return PaginatedResult<CategoryResponseDTO>.Create(
                items,
                totalCount,
                request.Page,
                request.PageSize,
                localizer.Get("CategoriesRetrievedSuccessfully"));
        }
    }

}
