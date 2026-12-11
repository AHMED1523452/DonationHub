using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using DonationHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using DonationEntity = DonationHub.Domain.Entities.Donation;

namespace DonationHub.Application.Features.Campaign.DeleteCampaign
{
    public class DeleteCampaignHandler : IRequestHandler<DeleteCampaignCommand, ResultValue<string>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;
        private readonly IAuthorizationService authService;
        private readonly ICurrentUserService userService;
        private readonly ICampaignCacheInvalidator campaignCacheInvalidator;

        public DeleteCampaignHandler(IUnitOfWork unitOfWork,
                                     TimeProvider timeProvider,
                                     IAuthorizationService _authService,
                                     ICurrentUserService userService,
                                     ICampaignCacheInvalidator campaignCacheInvalidator)
        {
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
            authService = _authService;
            this.userService = userService;
            this.campaignCacheInvalidator = campaignCacheInvalidator;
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

            var authValidation = await authService.AuthorizeAsync(userService.User,
                                                                  campaign,
                                                                  Policies.CampaignOwner.ToString());
            if (!authValidation.Succeeded)
                return Result.Failure<string>(CampaignErrorMessages.NotFound);

            campaign.Delete(timeProvider.GetUtcNow());

            await unitOfWork.SavechangesAsync(cancellationToken);
            await campaignCacheInvalidator.InvalidateCampaignAsync(campaign.Id, campaign.OwnerId, cancellationToken);

            return Result.Success<string>(campaign.Id.ToString());
        }
    }
}
