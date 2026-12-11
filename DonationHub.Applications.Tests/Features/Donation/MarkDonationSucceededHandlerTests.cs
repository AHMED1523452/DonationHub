using DonationHub.Application.Features.Donation.MarkDonationSucceeded;
using DonationHub.Applications.Tests.TestSupport;
using DonationHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using DonationEntity = DonationHub.Domain.Entities.Donation;

namespace DonationHub.Applications.Tests.Features.Donation;

public class MarkDonationSucceededHandlerTests
{
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly FixedTimeProvider clock = new(TestData.Now);
    private readonly FakeCampaignCacheInvalidator cacheInvalidator = new();

    private MarkDonationSucceededHandler Handler() => new(unitOfWork, clock, cacheInvalidator, new FakeDonationCacheInvalidator());

    private (DonationEntity Donation, CampaignEntity Campaign) SeedDonation(decimal amount = 25m,
                                                                            decimal goalAmount = 1000m)
    {
        var campaign = TestData.NewCampaign(Guid.NewGuid(), goalAmount);
        var donation = TestData.NewDonation(campaign.Id, amount);

        unitOfWork.Repository<CampaignEntity>().Seed(campaign);
        unitOfWork.Repository<DonationEntity>().Seed(donation);

        return (donation, campaign);
    }

    //. succeeding the donation closes it and raises the campaign amount
    [Fact]
    public async Task Handle_WithAPendingDonation_MarksItSucceededAndRaisesTheCampaign()
    {
        var (donation, campaign) = SeedDonation(amount: 25m);

        var result = await Handler().Handle(new MarkDonationSucceededCommand(donation.Id), CancellationToken.None);

        Assert.True(result.isSuccess);
        Assert.Equal(1, unitOfWork.SaveCount);

        Assert.Equal(nameof(DonationStatus.Succeeded), donation.Status);
        Assert.False(donation.IsPending);
        Assert.Equal("DN-2026-000001", donation.ReceiptNumber);
        Assert.Equal(TestData.Now.UtcDateTime, donation.CompleteAt);

        Assert.Equal(25m, campaign.RaisedAmount);
        Assert.Equal(nameof(CampaignStatus.Active), campaign.Status);

        Assert.Equal(donation.ReceiptNumber, result.Value.ReceiptNumber);
        Assert.Equal(nameof(DonationStatus.Succeeded), result.Value.Status);
    }

    //. a donation that is already in a final state is not processed again
    [Fact]
    public async Task Handle_WhenTheDonationIsNotPending_ReturnsInvalidState()
    {
        var (donation, campaign) = SeedDonation(amount: 25m);
        donation.MarkSucceeded(TestData.Now.UtcDateTime, "DN-2026-000009");

        var result = await Handler().Handle(new MarkDonationSucceededCommand(donation.Id), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Donation.InvalidState", result.Error.Code);
        Assert.Equal(0, unitOfWork.SaveCount);
        Assert.Equal(0m, campaign.RaisedAmount);
    }

    //. a row version race is retried, so a single conflict does not fail the request
    [Fact]
    public async Task Handle_WhenTheSaveThrowsAConcurrencyException_RetriesAndSucceeds()
    {
        var (donation, campaign) = SeedDonation(amount: 25m);
        unitOfWork.PendingSaveFailures.Enqueue(
            new DbUpdateConcurrencyException("The row version is stale."));

        var result = await Handler().Handle(new MarkDonationSucceededCommand(donation.Id), CancellationToken.None);

        Assert.True(result.isSuccess);
        Assert.Equal(2, unitOfWork.SaveCount);
        Assert.Equal(nameof(DonationStatus.Succeeded), donation.Status);
        Assert.Equal(25m, campaign.RaisedAmount);
    }

    //. after the last attempt the conflict is reported instead of being hidden
    [Fact]
    public async Task Handle_WhenEveryAttemptConflicts_ReturnsConcurrencyConflict()
    {
        var (donation, _) = SeedDonation(amount: 25m);

        for (var attempt = 0; attempt < 3; attempt++)
            unitOfWork.PendingSaveFailures.Enqueue(new DbUpdateConcurrencyException("The row version is stale."));

        var result = await Handler().Handle(new MarkDonationSucceededCommand(donation.Id), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Campaign.ConcurrencyConflict", result.Error.Code);
        Assert.Equal(3, unitOfWork.SaveCount);
    }
}
