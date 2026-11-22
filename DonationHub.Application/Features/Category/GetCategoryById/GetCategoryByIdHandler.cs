using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using MediatR;
using CategoryEntity = DonationHub.Domain.Entities.Category;

namespace DonationHub.Application.Features.Category.GetCategoryById
{
    public class GetCategoryByIdHandler : IRequestHandler<GetCategoryByIdQuery, ResultValue<CategoryResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;

        public GetCategoryByIdHandler(IUnitOfWork unitOfWork)
        {
            this.unitOfWork = unitOfWork;
        }

        public async Task<ResultValue<CategoryResponseDTO>> Handle(GetCategoryByIdQuery request,
                                                                   CancellationToken cancellationToken)
        {
            var repository = unitOfWork.Repository<CategoryEntity>();

            var category = await repository.GetTrackedAsync(
                item => item.Id == request.Id,
                false,
                cancellationToken,
                item => item.Campaigns);

            if (category is null)
                return Result.Failure<CategoryResponseDTO>(CategoryErrorMessages.NotFound);

            return Result.Success<CategoryResponseDTO>(new CategoryResponseDTO
            {
                Id = category.Id,
                NameAr = category.NameAr,
                NameEn = category.NameEn,
                DescriptionAr = category.DescriptionAr,
                DescriptionEn = category.DescriptionEn,
                IsActive = category.IsActive,
                CampaignsCount = category.Campaigns.Count,
                CreatedAt = category.CreatedAt
            });
        }
    }
}
