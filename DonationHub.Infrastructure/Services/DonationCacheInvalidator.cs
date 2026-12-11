using DonationHub.Application.Features.Donation;
using DonationHub.Application.Interfaces;

namespace DonationHub.Infrastructure.Services;

public sealed class DonationCacheInvalidator(ICacheService cache) : IDonationCacheInvalidator
{
    public Task InvalidateDonorDonationsAsync(Guid? donorId, CancellationToken cancellationToken = default)
        => donorId is Guid id
            ? cache.RemoveAsync(DonationCacheKeys.MineListVersion(id), cancellationToken)
            : Task.CompletedTask;
}
