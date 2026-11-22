using DonationHub.Application.Factories;
using DonationHub.Application.Features.Category.CreateCategory;
using DonationHub.Application.Features.Category.DeleteCategory;
using DonationHub.Applications.Tests.TestSupport;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using CategoryEntity = DonationHub.Domain.Entities.Category;

namespace DonationHub.Applications.Tests.Features.Category;

public class CategoryHandlerTests
{
    private readonly FakeUnitOfWork unitOfWork = new();
    private readonly FixedTimeProvider clock = new(TestData.Now);
    private readonly FakeCurrentUserService currentUser = new();

    private FakeRepository<CategoryEntity> Categories => unitOfWork.Repository<CategoryEntity>();

    private CategoryEntity SeedCategory(string nameEn = "Education")
    {
        var category = TestData.NewCategory(nameEn);
        Categories.Seed(category);

        return category;
    }

    [Fact]
    public async Task CreateCategoryHandle_WithADuplicatedName_ReturnsCategoryConflict()
    {
        SeedCategory("Education");

        var command = new CreateCategoryCommand(new CreateCategoryRequestDTO
        {
            NameAr = "تعليم",
            NameEn = "Education",
            DescriptionAr = "وصف",
            DescriptionEn = "description"
        });

        var result = await new CreateCategoryHandler(unitOfWork, new ModelFactory(clock), currentUser)
            .Handle(command, CancellationToken.None);

        Assert.Equal("Category.Conflict", result.Error.Code);
        Assert.Equal(0, unitOfWork.SaveCount);
    }

    //. the trimming of the text is a handler concern, so it is tested here and not in the domain
    [Fact]
    public async Task CreateCategoryHandle_WithPaddedTexts_SavesThemTrimmed()
    {
        currentUser.UserId = Guid.NewGuid();

        var command = new CreateCategoryCommand(new CreateCategoryRequestDTO
        {
            NameAr = "  صحة  ",
            NameEn = "  Health  ",
            DescriptionAr = "  وصف  ",
            DescriptionEn = "  description  "
        });

        var result = await new CreateCategoryHandler(unitOfWork, new ModelFactory(clock), currentUser)
            .Handle(command, CancellationToken.None);

        Assert.True(result.isSuccess);
        Assert.Equal(1, unitOfWork.SaveCount);

        var created = Assert.Single(Categories.Items);
        Assert.Equal("صحة", created.NameAr);
        Assert.Equal("Health", created.NameEn);
        Assert.Equal("وصف", created.DescriptionAr);
        Assert.Equal("description", created.DescriptionEn);
    }

    //. a category that owns campaigns cannot be deleted
    [Fact]
    public async Task DeleteCategoryHandle_WhenTheCategoryHasCampaigns_ReturnsHasCampaigns()
    {
        var category = SeedCategory();
        unitOfWork.Repository<CampaignEntity>().Seed(TestData.NewCampaign(category.Id));

        var result = await new DeleteCategoryHandler(unitOfWork, clock)
            .Handle(new DeleteCategoryCommand(category.Id), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Category.HasCampaigns", result.Error.Code);
        Assert.False(category.IsDeleted);
        Assert.Equal(0, unitOfWork.SaveCount);
    }
}
