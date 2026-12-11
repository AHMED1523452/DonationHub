using DonationHub.Application.Factories;
using DonationHub.Application.Features.Donation.CreateDonation;
using DonationHub.Application.Options;
using DonationHub.Applications.Tests.TestSupport;
using DonationHub.Domain.CustomErrors;
using DonationHub.Domain.Enums;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using DonationEntity = DonationHub.Domain.Entities.Donation;

namespace DonationHub.Applications.Tests.Features.Donation;

public class CreateDonationHandlerTests
{
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly FixedTimeProvider clock = new(TestData.Now);

    private CreateDonationHandler Handler() =>
        new(unitOfWork,
            new ModelFactory(clock),
            clock,
            Microsoft.Extensions.Options.Options.Create(new DonationOptions()),
            new FakeCurrentUserService(),
            new FakeDonationCacheInvalidator());

    private CampaignEntity SeedCampaign(decimal goalAmount = 1000m, DateTime? endDate = null)
    {
        var campaign = TestData.NewCampaign(Guid.NewGuid(), goalAmount, endDate: endDate);
        unitOfWork.Repository<CampaignEntity>().Seed(campaign);

        return campaign;
    }

    //. the pending donation is created and the whole flow is persisted once
    [Fact]
    public async Task Handle_WithAnActiveCampaign_AddsAPendingDonationAndSavesOnce()
    {
        var campaign = SeedCampaign();

        var result = await Handler().Handle(TestData.DonationCommand(campaign.Id, 25m), CancellationToken.None);

        Assert.True(result.isSuccess);
        Assert.Equal(1, unitOfWork.Repository<DonationEntity>().AddCount);
        Assert.Equal(1, unitOfWork.SaveCount);

        var donation = Assert.Single(unitOfWork.Repository<DonationEntity>().Items);
        Assert.True(donation.IsPending);
        Assert.Equal(25m, donation.Amount.Amount);
        Assert.Equal(CurrencyValues.EGP, donation.Amount.currency);
        Assert.Equal(campaign.Id, donation.CampaignId);
        Assert.Equal(donation.Id, result.Value.Id);
        Assert.Equal(nameof(DonationStatus.Pending), result.Value.Status);
    }

    //. an amount outside the configured range is rejected before anything is written
    [Theory]
    [InlineData(0)]
    [InlineData(0.99)]
    [InlineData(10000.01)]
    [InlineData(-25)]
    public async Task Handle_WithAnAmountOutsideTheAllowedRange_ReturnsAmountOutOfRange(decimal amount)
    {
        var campaign = SeedCampaign();

        var result = await Handler().Handle(TestData.DonationCommand(campaign.Id, amount), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Donation.AmountOutOfRange", result.Error.Code);
        Assert.Equal(0, unitOfWork.Repository<DonationEntity>().AddCount);
        Assert.Equal(0, unitOfWork.SaveCount);
    }

    //. a campaign in a final state does not accept donations
    [Theory]
    [InlineData(CampaignStatus.Completed)]
    [InlineData(CampaignStatus.Expired)]
    public async Task Handle_WhenTheCampaignIsNotActive_ReturnsCampaignNotActive(CampaignStatus status)
    {
        var campaign = SeedCampaign();
        campaign.ChangeStatus(status);

        var result = await Handler().Handle(TestData.DonationCommand(campaign.Id), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Campaign.NotActive", result.Error.Code);
        Assert.Equal(0, unitOfWork.Repository<DonationEntity>().AddCount);
        Assert.Equal(0, unitOfWork.SaveCount);
    }

    //. an active campaign whose end date has passed does not accept donations either
    [Fact]
    public async Task Handle_WhenTheEndDateHasPassed_ReturnsCampaignNotActive()
    {
        var campaign = SeedCampaign();
        clock.Now = TestData.Now.AddDays(31);

        var result = await Handler().Handle(TestData.DonationCommand(campaign.Id), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Campaign.NotActive", result.Error.Code);
        Assert.Equal(0, unitOfWork.Repository<DonationEntity>().AddCount);
        Assert.Equal(0, unitOfWork.SaveCount);
    }
}
