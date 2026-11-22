using DonationHub.Domain.Enums;
using System.Linq.Expressions;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using CategoryEntity = DonationHub.Domain.Entities.Category;

namespace DonationHub.Application.Features.Campaign.GetCampaignById
{
    //. The projection model or DTO (Achievement of DRY princoiple)
    public sealed class CampaignResponseDTO
    {
        public Guid Id { get; set; }
        public string TitleAr { get; set; } = string.Empty;
        public string TitleEn { get; set; } = string.Empty; 
        public string? DescriptionAr { get; set; }
        public string? DescriptionEn { get; set; }
        public string? BannerName { get; set; }
        public decimal GoalAmount { get; set; }
        public CurrencyValues Currency { get; set; }
        public decimal RaisedAmount { get; set; }
        //.  min(100, Raised / Goal * 100)
        public decimal ProgressPercent { get; set; }
        //. computed from TimeProvider and never negative
        public int DaysLeft { get; set; }
        public DateTime EndDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public Guid CategoryId { get; set; }
        public string? CategoryNameAr { get; set; }
        public string? CategoryNameEn { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
        //. the client sends this value back on update
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();

        //. one projection used by the list, the success stories and the by id queries
        //. Will take Campaign and convert it to the CampaignResponseDTO
        public static readonly Expression<Func<CampaignEntity, CampaignResponseDTO>> Projection =
            campaign => new CampaignResponseDTO
            {
                Id = campaign.Id,
                TitleAr = campaign.TitleAr,
                TitleEn = campaign.TitleEn,
                DescriptionAr = campaign.DescriptionAr,
                DescriptionEn = campaign.DescriptionEn,
                BannerName = campaign.BannerName,
                GoalAmount = campaign.GoalAmount.Amount,
                Currency = campaign.GoalAmount.currency,
                RaisedAmount = campaign.RaisedAmount,
                EndDate = campaign.EndDate,
                Status = campaign.Status,
                CategoryId = campaign.CategoryId,
                CategoryNameAr = campaign.Category == null ? null : campaign.Category.NameAr,
                CategoryNameEn = campaign.Category == null ? null : campaign.Category.NameEn,
                CreatedAt = campaign.CreatedAt,
                RowVersion = campaign.RowVersion
            };

        //. used after create and update where the campaign is a tracked entity and the category is already loaded
        public static CampaignResponseDTO From(CampaignEntity campaign, CategoryEntity? category = null)
        {
            var source = category ?? campaign.Category;

            return new CampaignResponseDTO
            {
                Id = campaign.Id,
                TitleAr = campaign.TitleAr,
                TitleEn = campaign.TitleEn,
                DescriptionAr = campaign.DescriptionAr,
                DescriptionEn = campaign.DescriptionEn,
                BannerName = campaign.BannerName,
                GoalAmount = campaign.GoalAmount.Amount,
                Currency = campaign.GoalAmount.currency,
                RaisedAmount = campaign.RaisedAmount,
                EndDate = campaign.EndDate,
                Status = campaign.Status,
                CategoryId = campaign.CategoryId,
                CategoryNameAr = source?.NameAr,
                CategoryNameEn = source?.NameEn,
                CreatedAt = campaign.CreatedAt,
                RowVersion = campaign.RowVersion
            };
        }

        //. daysLeft needs the clock, so it can't be translated inside the EF projection
        public CampaignResponseDTO WithMetrics(DateTime utcNow)
        {
            //. validation on the goal amount before hitting the domain layer 
            ProgressPercent = GoalAmount <= 0m
                ? 0m
                : Math.Min(100m, Math.Round(RaisedAmount / GoalAmount * 100m, 2));

            //. Days left for this Campaign
            DaysLeft = Math.Max(0, (EndDate.Date - utcNow.Date).Days);

            return this;
        }
    }
}
