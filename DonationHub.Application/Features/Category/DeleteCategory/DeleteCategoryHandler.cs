using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using MediatR;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using CategoryEntity = DonationHub.Domain.Entities.Category;

namespace DonationHub.Application.Features.Category.DeleteCategory
{
    public class DeleteCategoryHandler : IRequestHandler<DeleteCategoryCommand, ResultValue<string>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;

        public DeleteCategoryHandler(IUnitOfWork unitOfWork, TimeProvider timeProvider)
        {
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
        }

        public async Task<ResultValue<string>> Handle(DeleteCategoryCommand request,
                                                      CancellationToken cancellationToken)
        {
            var repository = unitOfWork.Repository<CategoryEntity>();

            //.getting the Category with tracking to delete process (soft)
            var category = await repository.GetTrackedAsync(
                item => item.Id == request.Id,
                false,
                cancellationToken);

            if (category is null)
                return Result.Failure<string>(CategoryErrorMessages.NotFound);

            var campaignsCount = await unitOfWork.Repository<CampaignEntity>()
                            .CountAsync(op => op.CategoryId == request.Id, cancellationToken);
            if (campaignsCount > 0)
                return Result.Failure<string>(CategoryErrorMessages.HasCampaigns);

            category.Delete(timeProvider.GetUtcNow());

            await unitOfWork.SavechangesAsync(cancellationToken);

            return Result.Success<string>(category.Id.ToString());
        }
    }
}
