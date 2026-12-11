using DonationHub.Application.Features.Donation.GetDonationById;
using DonationHub.Application.Interfaces;
using DonationHub.Domain.Common;
using DonationHub.Domain.CustomErrors;
using MediatR;
using Microsoft.EntityFrameworkCore;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using DonationEntity = DonationHub.Domain.Entities.Donation;

namespace DonationHub.Application.Features.Donation.MarkDonationSucceeded
{
    public class MarkDonationSucceededHandler
        : IRequestHandler<MarkDonationSucceededCommand, ResultValue<DonationResponseDTO>>
    {
        private const int MaxAttempts = 3;

        private readonly IUnitOfWork unitOfWork;
        private readonly TimeProvider timeProvider;
        private readonly ICampaignCacheInvalidator campaignCacheInvalidator;
        private readonly IDonationCacheInvalidator donationCacheInvalidator;

        public MarkDonationSucceededHandler(IUnitOfWork unitOfWork,
                                             TimeProvider timeProvider,
                                             ICampaignCacheInvalidator campaignCacheInvalidator,
                                             IDonationCacheInvalidator donationCacheInvalidator)
        {
            this.unitOfWork = unitOfWork;
            this.timeProvider = timeProvider;
            this.campaignCacheInvalidator = campaignCacheInvalidator;
            this.donationCacheInvalidator = donationCacheInvalidator;
        }

        public async Task<ResultValue<DonationResponseDTO>> Handle(MarkDonationSucceededCommand request,
                                                                   CancellationToken cancellationToken)
        {
            var donation = await unitOfWork.Repository<DonationEntity>()
                                            .GetTrackedAsync(donation => donation.Id == request.Id,
                                                             false,
                                                             cancellationToken);

            if (donation is null)
                return Result.Failure<DonationResponseDTO>(DonationErrorMessages.NotFound);

            if (!donation.IsPending)
                return Result.Failure<DonationResponseDTO>(DonationErrorMessages.InvalidState);

            var campaign = await unitOfWork.Repository<CampaignEntity>()
                                            .GetTrackedAsync(campaign => campaign.Id == donation.CampaignId,
                                                             false,
                                                             cancellationToken);

            if (campaign is null)
                return Result.Failure<DonationResponseDTO>(CampaignErrorMessages.NotFound);

            var utcNow = timeProvider.GetUtcNow().UtcDateTime;
            var sequence = await unitOfWork.NextReceiptSequenceAsync(cancellationToken);
            var receiptNumber = $"DN-{utcNow.Year}-{sequence:D6}";

            donation.MarkSucceeded(utcNow, receiptNumber);
            campaign.RecordDonation(donation.Amount.Amount);

            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await unitOfWork.SavechangesAsync(cancellationToken);
                    break;
                }
                catch (DbUpdateConcurrencyException exception)
                {
                    if (attempt >= MaxAttempts)
                        return Result.Failure<DonationResponseDTO>(CampaignErrorMessages.ConcurrencyConflict);

                    foreach (var entry in exception.Entries)
                    {
                        await entry.ReloadAsync(cancellationToken);

                        if (entry.Entity is CampaignEntity reloadedCampaign)
                            reloadedCampaign.RecordDonation(donation.Amount.Amount);

                        if (entry.Entity is DonationEntity reloadedDonation && reloadedDonation.IsPending)
                            reloadedDonation.MarkSucceeded(utcNow, receiptNumber);
                    }
                }
            }

            await campaignCacheInvalidator.InvalidateCampaignAsync(campaign.Id, campaign.OwnerId, cancellationToken);
            await donationCacheInvalidator.InvalidateDonorDonationsAsync(donation.CreatedByUserId, cancellationToken);

            return Result.Success(DonationResponseDTO.From(donation, campaign)
                                                      .WithLanguage(request.AcceptLanguage));
        }
    }
}
