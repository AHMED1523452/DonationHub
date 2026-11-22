using DonationHub.Domain.Entities;
using DonationHub.Domain.Tests.TestSupport;

namespace DonationHub.Domain.Tests.Entities;

public class SoftDeletableTests
{
    private static readonly FixedTimeProvider clock = new(new DateTimeOffset(2026, 2, 1, 8, 30, 0, TimeSpan.Zero));

    private static DateTimeOffset DeletedAt => clock.GetUtcNow();

    private static Category NewCategory() => new("تعليم", "Education", "وصف", "description");

    [Fact]
    public void Delete_WithAnExplicitTimestamp_MarksTheEntityAsDeleted()
    {
        var category = NewCategory();
        var deletedAt = clock.GetUtcNow();

        category.Delete(deletedAt);

        Assert.True(category.IsDeleted);
        Assert.Equal(deletedAt, category.DeletedAt);
    }
}
