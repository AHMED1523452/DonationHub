using DonationHub.Application.Factories;
using DonationHub.Application.Features.Donation.GetDonationById;
using DonationHub.Application.Interfaces;
using DonationHub.Application.Options;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using DonationHub.Domain.Enums;
using MediatR;
using Microsoft.Extensions.Options;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using DonationEntity = DonationHub.Domain.Entities.Donation;

namespace DonationHub.Application.Features.Donation.CreateDonation
{
    public class CreateDonationHandler : IRequestHandler<CreateDonationCommand, ResultValue<DonationResponseDTO>>
    {
        private readonly IUnitOfWork unitOfWork;
        private readonly IModelFactory modelFactory;
        private readonly TimeProvider timeProvider;
        private readonly DonationOptions donationOptions;
        private readonly ICurrentUserService userService;
        private readonly IDonationCacheInvalidator donationCacheInvalidator;

        public CreateDonationHandler(IUnitOfWork unitOfWork,
                                     IModelFactory modelFactory,
                                     TimeProvider timeProvider,
                                     IOptions<DonationOptions> donationOptions,
                                     ICurrentUserService userService,
                                     IDonationCacheInvalidator donationCacheInvalidator)
        {
            this.unitOfWork = unitOfWork;
            this.modelFactory = modelFactory;
            this.timeProvider = timeProvider;
            this.donationOptions = donationOptions.Value;
            this.userService = userService;
            this.donationCacheInvalidator = donationCacheInvalidator;
        }

        public async Task<ResultValue<DonationResponseDTO>> Handle(CreateDonationCommand request,
                                                                   CancellationToken cancellationToken)
        {
            var utcNow = timeProvider.GetUtcNow().UtcDateTime;

            var campaign = await unitOfWork.Repository<CampaignEntity>()
                                            .GetByIdAsyncWithoutTracking(
                                                campaign => campaign.Id == request.CampaignId,
                                                cancellationToken);

            //. validate if this 
            if (campaign is null)
                return Result.Failure<DonationResponseDTO>(CampaignErrorMessages.NotFound);

            //. if the endDate passed return NotAccpeting Donations message 
            if (campaign.Status != CampaignStatus.Active.ToString() || campaign.EndDate <= utcNow)
                return Result.Failure<DonationResponseDTO>(CampaignErrorMessages.NotAcceptingDonations);

            //. Setting the amount after the validation 
            var amount = request.RequestDTO.Amount;

            if (amount < donationOptions.MinAmount || amount > donationOptions.MaxAmount)
                return Result.Failure<DonationResponseDTO>(
                    DonationErrorMessages.AmountOutOfRange(donationOptions.MinAmount, donationOptions.MaxAmount));

            var donation = modelFactory.CreateDonation(amount,
                                                       campaign.GoalAmount.currency,
                                                       campaign.Id);

            await unitOfWork.Repository<DonationEntity>().AddAsync(donation, cancellationToken);
            await unitOfWork.SavechangesAsync(cancellationToken);
            await donationCacheInvalidator.InvalidateDonorDonationsAsync(userService.GetCurrentUserService(), cancellationToken);

            return Result.Success(DonationResponseDTO.From(donation, campaign)
                         .WithLanguage(request.AcceptLanguage));
        }
    }
}
