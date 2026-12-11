using DonationHub.Application.Interfaces;

namespace DonationHub.Applications.Tests.TestSupport;

internal sealed class FakeCampaignCacheInvalidator : ICampaignCacheInvalidator
{
    public List<Guid?> InvalidatedCampaignIds { get; } = [];

    public Task InvalidateCampaignAsync(Guid? campaignId, Guid? ownerId, CancellationToken cancellationToken = default)
    {
        InvalidatedCampaignIds.Add(campaignId);
        return Task.CompletedTask;
    }
}
