using DonationHub.Domain.Entities;

namespace DonationHub.Domain.Tests.Entities;

public class CategoryTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithABlankText_ThrowsArgumentException(string blank)
    {
        Assert.Throws<ArgumentException>(() => new Category(blank, "Education", "وصف", "description"));

        Assert.Throws<ArgumentException>(() => new Category("تعليم", blank, "وصف", "description"));

        Assert.Throws<ArgumentException>(() => new Category("تعليم", "Education", blank, "description"));

        Assert.Throws<ArgumentException>(() => new Category("تعليم", "Education", "وصف", blank));
    }
}
