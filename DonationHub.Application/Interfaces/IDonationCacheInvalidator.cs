namespace DonationHub.Application.Interfaces;

public interface IDonationCacheInvalidator
{
    Task InvalidateDonorDonationsAsync(Guid? donorId, CancellationToken cancellationToken = default);
}
