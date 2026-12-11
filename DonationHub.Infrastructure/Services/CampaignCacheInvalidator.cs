using DonationHub.Application.Features.Campaign;
using DonationHub.Application.Interfaces;

namespace DonationHub.Infrastructure.Services;

public sealed class CampaignCacheInvalidator(ICacheService cache) : ICampaignCacheInvalidator
{
    public async Task InvalidateCampaignAsync(Guid? campaignId, Guid? ownerId, CancellationToken cancellationToken = default)
    {
        await cache.RemoveAsync(CampaignCacheKeys.ListVersion, cancellationToken);
        if (ownerId is Guid owner)
            await cache.RemoveAsync(CampaignCacheKeys.MineListVersion(owner), cancellationToken);

        if (campaignId is Guid id)
        {
            await cache.RemoveAsync(CampaignCacheKeys.Detail(id, "ar"), cancellationToken);
            await cache.RemoveAsync(CampaignCacheKeys.Detail(id, "en"), cancellationToken);
        }
    }
}
