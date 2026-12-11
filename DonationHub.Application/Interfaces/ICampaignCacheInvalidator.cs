namespace DonationHub.Application.Interfaces;

public interface ICampaignCacheInvalidator
{
    Task InvalidateCampaignAsync(Guid? campaignId, Guid? ownerId, CancellationToken cancellationToken = default);
}
