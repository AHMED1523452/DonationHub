using DonationHub.Application.Features.Campaign.UpdateCampaign;
using DonationHub.Applications.Tests.TestSupport;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Moq;
using System.Security.Claims;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using CategoryEntity = DonationHub.Domain.Entities.Category;

namespace DonationHub.Applications.Tests.Features.Campaign;

public class UpdateCampaignHandlerTests
{
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly FixedTimeProvider clock = new(TestData.Now);
    private readonly FakeCurrentUserService currentUser = new();
    private readonly Mock<IAuthorizationService> authorization = new();
    private readonly FakeCampaignCacheInvalidator cacheInvalidator = new();
    private readonly CategoryEntity category;

    public UpdateCampaignHandlerTests()
    {
        category = TestData.NewCategory();
        unitOfWork.Repository<CategoryEntity>().Seed(category);

        //. the ownership policy belongs to the api pipeline, so only its success is stubbed here
        authorization.Setup(service => service.AuthorizeAsync(It.IsAny<ClaimsPrincipal>(),
                                                              It.IsAny<object>(),
                                                              It.IsAny<string>()))
                     .ReturnsAsync(AuthorizationResult.Success());
    }

    private UpdateCampaignHandler Handler() => new(unitOfWork, clock, currentUser, authorization.Object, cacheInvalidator);

    private CampaignEntity SeedCampaign(decimal goalAmount = 1000m)
    {
        var campaign = TestData.NewCampaign(category.Id, goalAmount).WithRowVersion(TestData.RowVersion);
        unitOfWork.Repository<CampaignEntity>().Seed(campaign);

        return campaign;
    }

    //. an unknown campaign is reported and nothing is saved
    [Fact]
    public async Task Handle_WithAnUnknownCampaignId_ReturnsCampaignNotFound()
    {
        var command = TestData.UpdateCommand(Guid.NewGuid(), category.Id);

        var result = await Handler().Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Campaign.NotFound", result.Error.Code);
        Assert.Equal(0, unitOfWork.SaveCount);
    }

    //. a row version race while saving is reported as Campaign.ConcurrencyConflict
    [Fact]
    public async Task Handle_WhenTheSaveThrowsAConcurrencyException_ReturnsConcurrencyConflict()
    {
        var campaign = SeedCampaign();
        unitOfWork.SaveException = new DbUpdateConcurrencyException("The row version is stale.");

        var command = TestData.UpdateCommand(campaign.Id, category.Id);

        var result = await Handler().Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Campaign.ConcurrencyConflict", result.Error.Code);
        Assert.Equal(1, unitOfWork.SaveCount);
    }

    //. the goal cannot be updated below the raised amount
    [Fact]
    public async Task Handle_WithAGoalBelowTheRaisedAmount_ReturnsGoalBelowRaised()
    {
        var campaign = SeedCampaign(goalAmount: 1000m);
        campaign.RecordDonation(900m);

        var command = TestData.UpdateCommand(campaign.Id, category.Id, goalAmount: 500m);

        var result = await Handler().Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Campaign.GoalBelowRaised", result.Error.Code);
        Assert.Equal(0, unitOfWork.SaveCount);
        Assert.Equal(1000m, campaign.GoalAmount.Amount);
    }
}
