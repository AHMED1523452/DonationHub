using DonationHub.Application.Factories;
using DonationHub.Application.Features.Campaign.CreateCampaign;
using DonationHub.Domain.CustomErrors;
using DonationHub.Domain.Enums;
using DonationHub.Applications.Tests.TestSupport;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using CategoryEntity = DonationHub.Domain.Entities.Category;

namespace DonationHub.Applications.Tests.Features.Campaign;

public class CreateCampaignHandlerTests
{
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly FixedTimeProvider clock = new(TestData.Now);
    private readonly FakeCurrentUserService currentUser = new();
    private readonly FakeCampaignCacheInvalidator cacheInvalidator = new();

    //. Create a new object of the Create Campaign handler to be used 
    private CreateCampaignHandler Handler() => new(unitOfWork, new ModelFactory(clock), clock, currentUser, cacheInvalidator);

    //. the category must exist; 12. a valid command adds the campaign once
    [Fact]
    public async Task Handle_WithAnUnknownCategory_ReturnsCategoryNotFoundWithoutSaving()
    {
        var command = TestData.CreateCommand(Guid.NewGuid());

        var result = await Handler().Handle(command, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Category.NotFound", result.Error.Code);
        Assert.Same(CategoryErrorMessages.NotFound, result.Error);
        Assert.Equal(0, unitOfWork.SaveCount);
        Assert.Equal(0, unitOfWork.Repository<CampaignEntity>().AddCount);
    }

    [Fact]
    public async Task Handle_WithAValidCommand_AddsTheCampaignAndSavesOnce()
    {
        var category = TestData.NewCategory();
        unitOfWork.Repository<CategoryEntity>().Seed(category);

        var command = TestData.CreateCommand(category.Id);

        var result = await Handler().Handle(command, CancellationToken.None);

        Assert.True(result.isSuccess);
        Assert.Equal(1, unitOfWork.SaveCount);
        Assert.Equal(1, unitOfWork.Repository<CampaignEntity>().AddCount);

        var campaign = Assert.Single(unitOfWork.Repository<CampaignEntity>().Items);
        Assert.Equal("New campaign", campaign.TitleEn);
        Assert.Equal(currentUser.GetCurrentUserService(), campaign.OwnerId);
        Assert.Equal(campaign.Id, result.Value.Id);
        Assert.Equal(0m, result.Value.ProgressPercent);
        Assert.Equal(30, result.Value.DaysLeft);
    }

    //. the trimming of the text is a handler concern, so it is tested here and not in the domain
    [Fact]
    public async Task Handle_WithPaddedTexts_AddsTheCampaignTrimmed()
    {
        var category = TestData.NewCategory();
        unitOfWork.Repository<CategoryEntity>().Seed(category);

        var command = new CreateCampaignCommand(new CreateCampaignRequestDTO
        {
            TitleAr = "  حملة جديدة  ",
            TitleEn = "  Trimmed campaign  ",
            DescriptionAr = "  وصف  ",
            DescriptionEn = "   ",
            BannerName = "  banner.png  ",
            GoalAmount = 1000m,
            Currency = CurrencyValues.EGP,
            EndDate = TestData.EndDate,
            CategoryId = category.Id
        });

        var result = await Handler().Handle(command, CancellationToken.None);

        Assert.True(result.isSuccess);

        var campaign = Assert.Single(unitOfWork.Repository<CampaignEntity>().Items);
        Assert.Equal("حملة جديدة", campaign.TitleAr);
        Assert.Equal("Trimmed campaign", campaign.TitleEn);
        Assert.Equal("وصف", campaign.DescriptionAr);
        Assert.Null(campaign.DescriptionEn);
        Assert.Equal("banner.png", campaign.BannerName);
    }
}
