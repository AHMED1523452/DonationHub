using DonationHub.Domain.Enums;

namespace DonationHub.Application.Features.Campaign.UpdateCampaign
{
    public sealed class UpdateCampaignRequestDTO
    {
        public string TitleAr { get; set; } = string.Empty;
        public string TitleEn { get; set; } = string.Empty;
        public string? DescriptionAr { get; set; }
        public string? DescriptionEn { get; set; }
        public string? BannerName { get; set; }
        public decimal GoalAmount { get; set; }
        public CurrencyValues Currency { get; set; } = CurrencyValues.USD;
        public DateTime EndDate { get; set; }
        public Guid CategoryId { get; set; }

        //. the RowVersion the client last read (base64 in JSON)
        public byte[] RowVersion { get; set; } = Array.Empty<byte>();
    }
}
