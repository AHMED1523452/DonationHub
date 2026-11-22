using System.Reflection;
using DonationHub.Application.Features.Campaign.CreateCampaign;
using DonationHub.Application.Features.Campaign.UpdateCampaign;
using DonationHub.Domain.Enums;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using CategoryEntity = DonationHub.Domain.Entities.Category;

namespace DonationHub.Applications.Tests.TestSupport;

//. one place for the "now" of the tests and for building valid entities and commands
public static class TestData
{
    public static readonly FixedTimeProvider Clock = new(new DateTimeOffset(2026, 1, 15, 10, 0, 0, TimeSpan.Zero));

    public static DateTimeOffset Now => Clock.GetUtcNow();

    public static DateTime EndDate => Clock.GetUtcNow().UtcDateTime.AddDays(30);

    //. Test data 
    public static readonly byte[] RowVersion = [1, 2, 3, 8];

    //. the identifiers are database generated, so the tests assign them the way EF would
    public static CategoryEntity NewCategory(string nameEn = "Education") =>
        new("تعليم", nameEn, "وصف", "description")
        {
            Id = Guid.NewGuid()
        };

    public static CampaignEntity NewCampaign(Guid categoryId,
                                             decimal goalAmount = 1000m,
                                             string titleEn = "Campaign",
                                             DateTime? endDate = null)
    {
        var campaign = new CampaignEntity("حملة",
                                          titleEn,
                                          "وصف",
                                          "description",
                                          null,
                                          goalAmount,
                                          CurrencyValues.EGP,
                                          endDate ?? EndDate,
                                          categoryId,
                                          Clock.GetUtcNow().UtcDateTime);

        typeof(CampaignEntity).GetProperty(nameof(CampaignEntity.Id), BindingFlags.Public |
                                                                         BindingFlags.Instance)!
                              .SetValue(campaign, Guid.NewGuid());

        return campaign;
    }

    //. RowVersion is a database generated column, so the tests seed it the way EF would
    //. Checking that the atabase created the row version when i create a new campaign
    public static CampaignEntity WithRowVersion(this CampaignEntity campaign, byte[] rowVersion)
    {
        typeof(CampaignEntity).GetProperty(nameof(CampaignEntity.RowVersion), BindingFlags.Public |
                                                                             BindingFlags.Instance)!
                              .SetValue(campaign, rowVersion);

        return campaign;
    }

    //. calling the commands that have the body to match the DRY principle 
    public static CreateCampaignCommand CreateCommand(Guid categoryId,
                                                      string titleEn = "New campaign",
                                                      decimal goalAmount = 1000m,
                                                      DateTime? endDate = null) =>
        new(new CreateCampaignRequestDTO
        {
            TitleAr = "حملة جديدة",
            TitleEn = titleEn,
            DescriptionAr = "وصف",
            DescriptionEn = "description",
            BannerName = null,
            GoalAmount = goalAmount,
            Currency = CurrencyValues.EGP,
            EndDate = endDate ?? EndDate,
            CategoryId = categoryId
        });

    public static UpdateCampaignCommand UpdateCommand(Guid campaignId,
                                                      Guid categoryId,
                                                      string titleEn = "Updated campaign",
                                                      decimal goalAmount = 1500m,
                                                      DateTime? endDate = null,
                                                      byte[]? rowVersion = null) =>
        new(campaignId, new UpdateCampaignRequestDTO
        {
            TitleAr = "حملة محدثة",
            TitleEn = titleEn,
            DescriptionAr = "وصف",
            DescriptionEn = "description",
            BannerName = null,
            GoalAmount = goalAmount,
            Currency = CurrencyValues.EGP,
            EndDate = endDate ?? EndDate,
            CategoryId = categoryId,
            RowVersion = rowVersion ?? RowVersion
        });
}
