using DonationHub.Application.Factories;
using DonationHub.Application.Features.Category.GetCategoryById;
using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using MediatR;
using CategoryEntity = DonationHub.Domain.Entities.Category;

namespace DonationHub.Application.Features.Category.CreateCategory
{
    public class CreateCategoryHandler : IRequestHandler<CreateCategoryCommand, ResultValue<CategoryResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly IModelFactory modelFactory;
        private readonly ICurrentUserService currentUserService;

        public CreateCategoryHandler(IUnitOfWork unitOfWork,
                                     IModelFactory modelFactory,
                                     ICurrentUserService currentUserService)
        {
            this.unitOfWork = unitOfWork;
            this.modelFactory = modelFactory;
            this.currentUserService = currentUserService;
        }

        public async Task<ResultValue<CategoryResponseDTO>> Handle(CreateCategoryCommand request,
                                                                   CancellationToken cancellationToken)
        {
            var repository = unitOfWork.Repository<CategoryEntity>();

            //. removing the spaces from start and end in text 
            var nameAr = request.requestDTO.NameAr.Trim();
            var nameEn = request.requestDTO.NameEn.Trim();

            //. check duplication for the name of the category 
            var existing = await repository.GetByIdAsyncWithoutTracking(
                category => category.NameAr == nameAr || category.NameEn == nameEn,
                cancellationToken);

            //. return conflict error if the duplication is exist 
            if (existing is not null)
                return Result.Failure<CategoryResponseDTO>(CategoryErrorMessages.AlreadyExists);

            var category = modelFactory.CreateCategory(nameAr,
                                                       nameEn,
                                                       request.requestDTO.DescriptionAr.Trim(),
                                                       request.requestDTO.DescriptionEn.Trim());

            category.CreatedByUserId = currentUserService.GetCurrentUserService()!;
            category.CreatedByIP = currentUserService.UserIP()!; //. must be existed (The user is logged in as an admin)

            await repository.AddAsync(category, cancellationToken);
            await unitOfWork.SavechangesAsync(cancellationToken);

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
