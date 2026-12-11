using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;

namespace DonationHub.Domain.Tests.Entities;

public class DonationTests
{
    [Theory]
    [InlineData(0.99)]
    [InlineData(0)]
    [InlineData(10000.01)]
    [InlineData(-10)]
    public void Constructor_WithAmountOutsideTheAllowedRange_ThrowsArgumentOutOfRangeException(decimal amount)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => new Donation(amount, CurrencyValues.EGP, Guid.NewGuid()));

        Assert.Equal("donationAmount", exception.ParamName);
    }

    //. the boundaries themselves are allowed
    [Theory]
    [InlineData(1.00)]
    [InlineData(10000.00)]
    public void Constructor_WithAnAmountOnTheBoundary_CreatesTheDonation(decimal amount)
    {
        var donation = new Donation(amount, CurrencyValues.EGP, Guid.NewGuid());

        Assert.Equal(amount, donation.Amount.Amount);
        Assert.True(donation.IsPending);
    }

    //. a donation in a final state cannot change
    [Fact]
    public void MarkSucceeded_WhenTheDonationIsAlreadySucceeded_ThrowsInvalidOperationException()
    {
        var donation = new Donation(25.00m, CurrencyValues.EGP, Guid.NewGuid());
        donation.MarkSucceeded(new DateTime(2026, 1, 15, 10, 0, 0, DateTimeKind.Utc), "DN-2026-000001");

        Assert.False(donation.IsPending);

        var exception = Assert.Throws<InvalidOperationException>(
            () => donation.MarkSucceeded(new DateTime(2026, 1, 15, 11, 0, 0, DateTimeKind.Utc), "DN-2026-000002"));

        Assert.Contains("pending", exception.Message);
    }
}
