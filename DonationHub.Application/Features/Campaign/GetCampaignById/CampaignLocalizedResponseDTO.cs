using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Campaign.GetCampaignById
{
    //. public endpoints return one language chosen by Accept-Language (ar, otherwise en)
    public sealed class CampaignLocalizedResponseDTO
    {
        public Guid Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? BannerName { get; set; }
        public decimal GoalAmount { get; set; }
        public CurrencyValues Currency { get; set; }
        public decimal RaisedAmount { get; set; }
        public decimal ProgressPercent { get; set; }
        public int DaysLeft { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public Guid CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        public static CampaignLocalizedResponseDTO From(CampaignResponseDTO campaign, string? acceptLanguage)
        {
            var useArabic = IsArabic(acceptLanguage);

            return new CampaignLocalizedResponseDTO
            {
                Id = campaign.Id,
                Title = useArabic ? campaign.TitleAr : campaign.TitleEn,
                Description = useArabic ? campaign.DescriptionAr : campaign.DescriptionEn,
                BannerName = campaign.BannerName,
                GoalAmount = campaign.GoalAmount,
                Currency = campaign.Currency,
                RaisedAmount = campaign.RaisedAmount,
                ProgressPercent = campaign.ProgressPercent,
                DaysLeft = campaign.DaysLeft,
                EndDate = campaign.EndDate,
                Status = campaign.Status,
                CategoryId = campaign.CategoryId,
                CategoryName = useArabic ? campaign.CategoryNameAr : campaign.CategoryNameEn,
                CreatedAt = campaign.CreatedAt,
                RowVersion = campaign.RowVersion
            };
        }

        //. "ar" or "ar-EG" select Arabic, anything else (or a missing header) falls back to English
        public static bool IsArabic(string? acceptLanguage)
        {
            if (string.IsNullOrWhiteSpace(acceptLanguage))
                return false;

            //. Splitting  the Accept-Language header by commas and semicolons to get the first language preference
            var first = acceptLanguage.Split(',')[0].Split(';')[0].Trim();

            return first.StartsWith("ar", StringComparison.OrdinalIgnoreCase);
        }
    }
}
