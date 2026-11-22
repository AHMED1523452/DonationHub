using DonationHub.Application.Features.Campaign.GetCampaignById;
using DonationHub.Applications.Tests.TestSupport;

namespace DonationHub.Applications.Tests.Features.Campaign;

//. the progress and the days left are pure calculations on the DTO
public class CampaignMetricsTests
{
    //. Test values 
    private static CampaignResponseDTO Campaign(decimal goalAmount, decimal raisedAmount, DateTime endDate) =>
        new()
        {
            Id = Guid.NewGuid(),
            GoalAmount = goalAmount,
            RaisedAmount = raisedAmount,
            EndDate = endDate
        };

    [Fact]
    public void WithMetrics_WhenRaisedExceedsTheGoal_CapsTheProgressAtOneHundred()
    {
        var campaign = Campaign(100m, 250m, TestData.EndDate); //. Test data EndDate is now.AddDays(30)

        campaign.WithMetrics(TestData.Now.UtcDateTime);

        Assert.Equal(100m, campaign.ProgressPercent);
    }

    [Fact]
    public void WithMetrics_WhenTheEndDateHasPassed_ReturnsZeroDaysLeft()
    {
        var utcNow = TestData.Now.UtcDateTime;
        var campaign = Campaign(1000m, 0m, utcNow.Date.AddDays(-5));

        campaign.WithMetrics(utcNow);

        Assert.Equal(0, campaign.DaysLeft);
    }
}
