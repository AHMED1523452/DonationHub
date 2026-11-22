using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using MediatR;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using DonationEntity = DonationHub.Domain.Entities.Donation;

namespace DonationHub.Application.Features.Campaign.DeleteCampaign
{
    public class DeleteCampaignHandler : IRequestHandler<DeleteCampaignCommand, ResultValue<string>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;

        public DeleteCampaignHandler(IUnitOfWork unitOfWork,
                                     TimeProvider timeProvider)
        {
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
        }

        public async Task<ResultValue<string>> Handle(DeleteCampaignCommand request,
                                                      CancellationToken cancellationToken)
        {
            var repository = unitOfWork.Repository<CampaignEntity>();

            //. getting the campaign with tracking to do the soft delete
            var campaign = await repository.GetTrackedAsync(
                campaign => campaign.Id == request.Id,
                false, 
                cancellationToken);

            if (campaign is null)
                return Result.Failure<string>(CampaignErrorMessages.NotFound);

            //. a campaign that already received donations keeps its financial history
            var donationsCount = await unitOfWork.Repository<DonationEntity>()
                                                     .CountAsync(donation => donation.CampaignId == request.Id,
                                                                 cancellationToken);

            //. there are related donations and that's meanign taht the campaign can't be deleted 
            if (donationsCount > 0)
                return Result.Failure<string>(CampaignErrorMessages.CannotBeDeleted);

            campaign.Delete(timeProvider.GetUtcNow());

            await unitOfWork.SavechangesAsync(cancellationToken);

            return Result.Success<string>(campaign.Id.ToString());
        }
    }
}
