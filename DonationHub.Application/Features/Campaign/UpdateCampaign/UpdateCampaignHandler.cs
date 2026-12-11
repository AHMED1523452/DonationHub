using DonationHub.Application.Features.Campaign.GetCampaignById;
using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using DonationHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using CategoryEntity = DonationHub.Domain.Entities.Category;

namespace DonationHub.Application.Features.Campaign.UpdateCampaign
{
    public class UpdateCampaignHandler : IRequestHandler<UpdateCampaignCommand, ResultValue<CampaignResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;
        private readonly ICurrentUserService userService;
        private readonly IAuthorizationService authService;
        private readonly ICampaignCacheInvalidator campaignCacheInvalidator;

        public UpdateCampaignHandler(IUnitOfWork unitOfWork,
                                     TimeProvider timeProvider,
                                     ICurrentUserService userService,
                                     IAuthorizationService _authService,
                                     ICampaignCacheInvalidator campaignCacheInvalidator)
        {
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
            this.userService = userService;
            authService = _authService;
            this.campaignCacheInvalidator = campaignCacheInvalidator;
        }

        public async Task<ResultValue<CampaignResponseDTO>> Handle(UpdateCampaignCommand request,
                                                                   CancellationToken cancellationToken)
        {
            var requestDTO = request.RequestDTO;
            var utcNow = timeProvider.GetUtcNow().UtcDateTime;

            var repository = unitOfWork.Repository<CampaignEntity>();

            var campaign = await repository.GetTrackedAsync(
                campaign => campaign.Id == request.Id,
                false,
                cancellationToken);

            if (campaign is null)
                return Result.Failure<CampaignResponseDTO>(CampaignErrorMessages.NotFound);

            //. a campaign in a final state is never edited (Campaign.NotActive)
            if (campaign.IsFinalState)
                return Result.Failure<CampaignResponseDTO>(CampaignErrorMessages.NotActive);

            //. the end date must stay in the future (Campaign.EndDateInPast)
            if (requestDTO.EndDate <= utcNow)
                return Result.Failure<CampaignResponseDTO>(CampaignErrorMessages.EndDateInPast);

            //.  the goal can't drop below what was already raised (Campaign.GoalBelowRaised)
            if (requestDTO.GoalAmount < campaign.RaisedAmount)
                return Result.Failure<CampaignResponseDTO>(CampaignErrorMessages.GoalBelowRaised);

            //. this is the first change for the current row version that existing in the database
            //. validating if the row version is null or not if null that's meaning that there is a logic error
            //. a stale RowVersion means another writer saved first (Campaign.ConcurrencyConflict)
            if (requestDTO.RowVersion is null || !campaign.RowVersion.SequenceEqual(requestDTO.RowVersion)) //. row version creation should in sequence and that's meaning that there is a validation here
                return Result.Failure<CampaignResponseDTO>(CampaignErrorMessages.ConcurrencyConflict);

            var category = await unitOfWork.Repository<CategoryEntity>()
                                            .GetByIdAsyncWithoutTracking(category => category.Id == requestDTO.CategoryId,
                                                                         cancellationToken);

            if (category is null)
                return Result.Failure<CampaignResponseDTO>(CategoryErrorMessages.NotFound);

            //. remove the spaces before and after the text
            var titleAr = requestDTO.TitleAr.Trim();
            var titleEn = requestDTO.TitleEn.Trim();

            //. without tracking to avoid uploading the data in memory
            var duplicate = await repository.GetByIdAsyncWithoutTracking(
                campaign => campaign.Id != request.Id
                            && (campaign.TitleAr == titleAr || campaign.TitleEn == titleEn),
                cancellationToken);

            if (duplicate is not null)
                return Result.Failure<CampaignResponseDTO>(CampaignErrorMessages.AlreadyExists);

            var authValidation = await authService.AuthorizeAsync(userService.User,
                                                                  campaign, Policies.CampaignOwner.ToString());

            if(!authValidation.Succeeded)
            {
                return Result.Failure<CampaignResponseDTO>(CampaignErrorMessages.NotFound);
            }

            //. the update rules (goal not below the raised amount, future end date) live in the domain
            campaign.Update(titleAr,
                            titleEn,
                            requestDTO.DescriptionAr?.Trim(),
                            requestDTO.DescriptionEn?.Trim(),
                            requestDTO.BannerName?.Trim(),
                            requestDTO.GoalAmount,
                            requestDTO.Currency,
                            requestDTO.EndDate,
                            category.Id,
                            utcNow,
                            userService.GetCurrentUserService());

            //. a row version race between the check above and the save is reported as the same conflict
            try
            {
                await unitOfWork.SavechangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Result.Failure<CampaignResponseDTO>(CampaignErrorMessages.ConcurrencyConflict);
            }
            //. remove the old data to list new data after first request for it
            await campaignCacheInvalidator.InvalidateCampaignAsync(campaign.Id, campaign.OwnerId, cancellationToken);

            return Result.Success<CampaignResponseDTO>(
                CampaignResponseDTO.From(campaign, category).WithMetrics(utcNow));
        }
    }
}
