using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using DonationHub.Domain.Tests.TestSupport;

namespace DonationHub.Domain.Tests.Entities;

public class PaymentAttemptTests
{
    [Fact]
    public void Constructor_WithValidData_CreatesAnAttemptInCreatedStatus()
    {
        var donationId = Guid.NewGuid();

        var attempt = new PaymentAttempt("cs_test_123", 75.5m, CurrencyValues.USD, donationId);

        Assert.Equal("cs_test_123", attempt.StripeCheckoutSessionId);
        Assert.Equal(75.5m, attempt.Amount.Amount);
        Assert.Equal(PaymentAttemptStatus.Created.ToString(), attempt.Status);
        Assert.Equal(donationId, attempt.DonationId);
    }
}

public class RefreshTokensTests
{
    private static readonly FixedTimeProvider clock = new(new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero));

    [Fact]
    public void Constructor_WhenExpiryIsNotAfterCreation_ThrowsArgumentOutOfRangeException()
    {
        var createdAt = clock.GetUtcNow();

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RefreshTokens("user-1", "hash", null, createdAt, createdAt));

        Assert.Throws<ArgumentOutOfRangeException>(
            () => new RefreshTokens("user-1", "hash", null, createdAt, createdAt.AddDays(-1)));
    }
}
