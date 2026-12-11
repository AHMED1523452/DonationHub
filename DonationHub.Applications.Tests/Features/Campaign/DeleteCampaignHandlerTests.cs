using DonationHub.Application.Features.Campaign.DeleteCampaign;
using DonationHub.Applications.Tests.TestSupport;
using DonationHub.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Moq;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using CategoryEntity = DonationHub.Domain.Entities.Category;
using DonationEntity = DonationHub.Domain.Entities.Donation;

namespace DonationHub.Applications.Tests.Features.Campaign;

public class DeleteCampaignHandlerTests
{
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly FixedTimeProvider clock = new(TestData.Now);
    private readonly FakeCurrentUserService currentUser = new();
    private readonly Mock<IAuthorizationService> authorization = new();
    private readonly FakeCampaignCacheInvalidator cacheInvalidator = new();
    private readonly CampaignEntity campaign;

    public DeleteCampaignHandlerTests()
    {
        var category = TestData.NewCategory();
        campaign = TestData.NewCampaign(category.Id);

        unitOfWork.Repository<CategoryEntity>().Seed(category);
        unitOfWork.Repository<CampaignEntity>().Seed(campaign);
    }

    private DeleteCampaignHandler Handler() => new(unitOfWork, clock, authorization.Object, currentUser, cacheInvalidator);

    [Fact]
    public async Task Handle_WhenTheCampaignHasDonations_ReturnsCampaignConflict()
    {
        unitOfWork.Repository<DonationEntity>()
                  .Seed(new DonationEntity(50m, CurrencyValues.EGP, campaign.Id));

        var result = await Handler().Handle(new DeleteCampaignCommand(campaign.Id), CancellationToken.None);

        Assert.Equal("Campaign.Conflict", result.Error.Code);
        Assert.False(campaign.IsDeleted);
        Assert.Equal(0, unitOfWork.SaveCount);
    }
}
