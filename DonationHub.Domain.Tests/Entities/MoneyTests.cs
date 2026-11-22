using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;

namespace DonationHub.Domain.Tests.Entities;

public class MoneyTests
{
    [Fact]
    public void Constructor_WithPositiveAmount_KeepsTheAmountAndTheCurrency()
    {
        var money = new Money(150.50m, CurrencyValues.EGP);

        Assert.Equal(150.50m, money.Amount);
        Assert.Equal(CurrencyValues.EGP, money.currency);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-10000)]
    public void Constructor_WithNonPositiveAmount_ThrowsArgumentOutOfRangeException(decimal amount)
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new Money(amount, CurrencyValues.USD));

        Assert.Equal("amount", exception.ParamName);
    }
}
