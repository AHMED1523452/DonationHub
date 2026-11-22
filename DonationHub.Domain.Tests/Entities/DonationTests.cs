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
}
