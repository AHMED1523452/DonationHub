using DonationHub.Domain.Entities;
using DonationHub.Domain.Enums;
using DonationHub.Domain.Tests.TestSupport;

namespace DonationHub.Domain.Tests.Entities;

public class CampaignTests
{
    //. (Taking time from Time Provider) Avoiding take it from the DateTime as static value 
    private static readonly FixedTimeProvider clock = new(new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero));

    private static DateTime UtcNow => clock.GetUtcNow().UtcDateTime;

    private static Campaign NewCampaign(decimal goalAmount = 1000m, DateTime? endDate = null) =>
        new("حملة تعليمية",
            "Education campaign",
            "وصف",
            "description",
            "banner.png",
            goalAmount,
            CurrencyValues.EGP,
            endDate ?? UtcNow.AddDays(30),
            Guid.NewGuid(),
            UtcNow,
            Guid.NewGuid());

    //. the goal amount must be greater than zero
    //. checkig throwing 
    [Fact]
    public void Constructor_WithZeroGoal_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => NewCampaign(0m));

        Assert.Equal("amount", exception.ParamName);
    }

    //. the end date cannot be in the past
    [Fact]
    public void Constructor_WithPastEndDate_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(
            () => NewCampaign(endDate: UtcNow.AddDays(-1))); 

        Assert.Equal("endDate", exception.ParamName);
    }

    //. a campaign in a final state cannot be updated
    [Theory]
    [InlineData(CampaignStatus.Completed)]
    [InlineData(CampaignStatus.Expired)]
    public void Update_WhenCampaignIsInAFinalState_ThrowsInvalidOperationException(CampaignStatus finalStatus)
    {
        var campaign = NewCampaign();
        campaign.ChangeStatus(finalStatus);

        Assert.True(campaign.IsFinalState);

        var exception = Assert.Throws<InvalidOperationException>(
            () => campaign.Update("عنوان جديد",
                                  "New title",
                                  null,
                                  null,
                                  null,
                                  2000m,
                                  CurrencyValues.EGP,
                                  UtcNow.AddDays(60),
                                  campaign.CategoryId,
                                  UtcNow,
                                  campaign.OwnerId));

        Assert.Contains("final state", exception.Message); //. the exception message must be contained the final state as words
    }

    //. the campaign becomes completed once the goal is reached
    [Fact]
    public void RecordDonation_WhenRaisedReachesTheGoal_CompletesTheCampaign()
    {
        //. setting up
        var campaign = NewCampaign(goalAmount: 1000m);

        campaign.RecordDonation(400m);
        Assert.Equal(400m, campaign.RaisedAmount);
        Assert.Equal(CampaignStatus.Active.ToString(), campaign.Status);
        Assert.False(campaign.IsFinalState);

        campaign.RecordDonation(600m);

        Assert.Equal(1000m, campaign.RaisedAmount);
        Assert.Equal(CampaignStatus.Completed.ToString(), campaign.Status);
        Assert.True(campaign.IsFinalState);
    }

    [Fact]
    public void Constructor_WithValidDetails_CreatesActiveCampaignWithNothingRaised()
    {
        var campaign = NewCampaign();

        Assert.Equal(0m, campaign.RaisedAmount);
        Assert.Equal(CampaignStatus.Active.ToString(), campaign.Status);
        Assert.False(campaign.IsFinalState);
        Assert.Equal(1000m, campaign.GoalAmount.Amount);
    }
}
