using DonationHub.Application.Features.Category.GetCategoryById;
using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using MediatR;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using CategoryEntity = DonationHub.Domain.Entities.Category;

namespace DonationHub.Application.Features.Category.UpdateCategory
{
    public class UpdateCategoryHandler : IRequestHandler<UpdateCategoryCommand, ResultValue<CategoryResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;

        public UpdateCategoryHandler(IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
        }

        public async Task<ResultValue<CategoryResponseDTO>> Handle(UpdateCategoryCommand request,
                                                                   CancellationToken cancellationToken)
        {
            var repository = unitOfWork.Repository<CategoryEntity>();

            var category = await repository.GetTrackedAsync(
                item => item.Id == request.Id,
                ignoreQueryFilters: true,
                cancellationToken: cancellationToken);

            if (category is null)
                return Result.Failure<CategoryResponseDTO>(CategoryErrorMessages.NotFound);

            var campaignsCount = await unitOfWork.Repository<CampaignEntity>()
                                                .CountAsync(campaign => campaign.CategoryId == category.Id,
                                                            cancellationToken);
            if (campaignsCount > 0 && request.requestDTO.IsActive is false)
                return Result.Failure<CategoryResponseDTO>(CategoryErrorMessages.CannotBeDeactivated);

            var nameAr = request.requestDTO.NameAr.Trim();
            var nameEn = request.requestDTO.NameEn.Trim();

            var duplicate = await repository.GetByIdAsyncWithoutTracking(
                item => item.Id != request.Id && (item.NameAr == nameAr || item.NameEn == nameEn),
                cancellationToken);

            if (duplicate is not null)
                return Result.Failure<CategoryResponseDTO>(CategoryErrorMessages.AlreadyExists);

            category.Update(nameAr,
                            nameEn,
                            request.requestDTO.DescriptionAr.Trim(),
                            request.requestDTO.DescriptionEn.Trim());

            category.IsActive = request.requestDTO.IsActive;
            category.UpdatedAt = timeProvider.GetUtcNow().UtcDateTime;

            await unitOfWork.SavechangesAsync(cancellationToken);

            return Result.Success<CategoryResponseDTO>(new CategoryResponseDTO
            {
                Id = category.Id,
                NameAr = category.NameAr,
                NameEn = category.NameEn,
                DescriptionAr = category.DescriptionAr,
                DescriptionEn = category.DescriptionEn,
                IsActive = category.IsActive,
                CampaignsCount = campaignsCount,
                CreatedAt = category.CreatedAt
            });
        }
    }
}
