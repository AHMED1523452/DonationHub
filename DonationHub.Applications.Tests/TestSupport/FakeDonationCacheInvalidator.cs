using DonationHub.Application.Interfaces;

namespace DonationHub.Applications.Tests.TestSupport;

internal sealed class FakeDonationCacheInvalidator : IDonationCacheInvalidator
{
    public List<Guid?> InvalidatedDonorIds { get; } = [];

    public Task InvalidateDonorDonationsAsync(Guid? donorId, CancellationToken cancellationToken = default)
    {
        InvalidatedDonorIds.Add(donorId);
        return Task.CompletedTask;
    }
}
