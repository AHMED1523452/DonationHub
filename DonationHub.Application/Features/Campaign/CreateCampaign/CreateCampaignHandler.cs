using DonationHub.Application.Factories;
using DonationHub.Application.Features.Campaign.GetCampaignById;
using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using MediatR;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using CategoryEntity = DonationHub.Domain.Entities.Category;

namespace DonationHub.Application.Features.Campaign.CreateCampaign
{
    public class CreateCampaignHandler : IRequestHandler<CreateCampaignCommand, ResultValue<CampaignResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly IModelFactory modelFactory;
        private readonly TimeProvider timeProvider;
        private readonly ICurrentUserService userService;
        private readonly ICampaignCacheInvalidator campaignCacheInvalidator;

        public CreateCampaignHandler(IUnitOfWork unitOfWork,
                                     IModelFactory modelFactory,
                                     TimeProvider timeProvider,
                                     ICurrentUserService userService,
                                     ICampaignCacheInvalidator campaignCacheInvalidator)
        {
            this.unitOfWork = unitOfWork;
            this.modelFactory = modelFactory;
            this.timeProvider = timeProvider;
            this.userService = userService;
            this.campaignCacheInvalidator = campaignCacheInvalidator;
        }

        public async Task<ResultValue<CampaignResponseDTO>> Handle(CreateCampaignCommand request,
                                                                   CancellationToken cancellationToken)
        {
            var requestDTO = request.RequestDTO;
            var utcNow = timeProvider.GetUtcNow().UtcDateTime;

            //. the end date is checked before the domain so the code reaches the client
            if (requestDTO.EndDate <= utcNow)
                return Result.Failure<CampaignResponseDTO>(CampaignErrorMessages.EndDateInPast);

            //. the campaign must belong to an existing (not deleted and active) category
            var category = await unitOfWork.Repository<CategoryEntity>()
                                            .GetByIdAsyncWithoutTracking(category => category.Id == requestDTO.CategoryId,
                                                                         cancellationToken);

            if (category is null)
                return Result.Failure<CampaignResponseDTO>(CategoryErrorMessages.NotFound);

            var repository = unitOfWork.Repository<CampaignEntity>();

            var titleAr = requestDTO.TitleAr.Trim();
            var titleEn = requestDTO.TitleEn.Trim();

            //. check duplication for the titles of the campaign
            var duplicate = await repository.GetByIdAsyncWithoutTracking(
                campaign => campaign.TitleAr == titleAr || campaign.TitleEn == titleEn,
                cancellationToken);

            if (duplicate is not null)
                return Result.Failure<CampaignResponseDTO>(CampaignErrorMessages.AlreadyExists);


            //. the campaign is always created through the factory (the factory owns the timestamps)
            var campaign = modelFactory.CreateCampaign(titleAr,
                                                       titleEn,
                                                       requestDTO.DescriptionAr?.Trim(),
                                                       requestDTO.DescriptionEn?.Trim(),
                                                       requestDTO.BannerName?.Trim(),
                                                       requestDTO.GoalAmount,
                                                       requestDTO.Currency,
                                                       requestDTO.EndDate,
                                                       category.Id,
                                                       userService.GetCurrentUserService()); //. Owner Id

            await repository.AddAsync(campaign, cancellationToken);
            await unitOfWork.SavechangesAsync(cancellationToken);
            await campaignCacheInvalidator.InvalidateCampaignAsync(campaign.Id, campaign.OwnerId, cancellationToken);

            return Result.Success<CampaignResponseDTO>(
                CampaignResponseDTO.From(campaign, category).WithMetrics(utcNow));
        }
    }
}
