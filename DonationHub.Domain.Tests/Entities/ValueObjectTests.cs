using DonationHub.Domain.Entities;

namespace DonationHub.Domain.Tests.Entities;

public class ValueObjectTests
{
    private sealed class PairValueObject(object first, object second) : ValueObject
    {
        public override IEnumerable<object> GetAtomicValues()
        {
            yield return first;
            yield return second;
        }
    }

    [Fact]
    public void Equals_WithTheSameAtomicValues_ReturnsTrue()
    {
        Assert.True(new PairValueObject("a", 1).Equals(new PairValueObject("a", 1)));
    }
}
