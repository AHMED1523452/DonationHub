using DonationHub.Application.Features.Campaign.GetCampaignById;
using DonationHub.Domain.Enums;
using System.Linq.Expressions;
using CampaignEntity = DonationHub.Domain.Entities.Campaign;
using DonationEntity = DonationHub.Domain.Entities.Donation;

namespace DonationHub.Application.Features.Donation.GetDonationById
{
    public sealed class DonationResponseDTO
    {
        public Guid Id { get; set; }
        public Guid CampaignId { get; set; }
        public string? CampaignTitle { get; set; }
        public string? CampaignTitleAr { get; set; }
        public string? CampaignTitleEn { get; set; }
        public decimal Amount { get; set; }
        public CurrencyValues Currency { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTimeOffset CreatedAt { get; set; }
        public DateTime? CompleteAt { get; set; }
        public string? ReceiptNumber { get; set; }

        //. Expression that Carrying Donation Entity and returning the Donation Response DTO
        public static readonly Expression<Func<DonationEntity, DonationResponseDTO>> Projection =
            donation => new DonationResponseDTO
            {
                Id = donation.Id,
                CampaignId = donation.CampaignId,
                CampaignTitleAr = donation.Campaign == null ? null : donation.Campaign.TitleAr,
                CampaignTitleEn = donation.Campaign == null ? null : donation.Campaign.TitleEn,
                Amount = donation.Amount.Amount,
                Currency = donation.Amount.currency,
                Status = donation.Status,
                CreatedAt = donation.CreatedAt,
                CompleteAt = donation.CompleteAt,
                ReceiptNumber = donation.ReceiptNumber
            };

        public static DonationResponseDTO From(DonationEntity donation, CampaignEntity? campaign = null)
            => new()
            {
                Id = donation.Id,
                CampaignId = donation.CampaignId,
                CampaignTitleAr = campaign?.TitleAr ?? donation.Campaign?.TitleAr,
                CampaignTitleEn = campaign?.TitleEn ?? donation.Campaign?.TitleEn,
                Amount = donation.Amount.Amount,
                Currency = donation.Amount.currency,
                Status = donation.Status,
                CreatedAt = donation.CreatedAt,
                CompleteAt = donation.CompleteAt,
                ReceiptNumber = donation.ReceiptNumber
            };

        public DonationResponseDTO WithLanguage(string? acceptLanguage)
        {
            //. Only validate on the language that existing in the localized capmaign 
            CampaignTitle = CampaignLocalizedResponseDTO.IsArabic(acceptLanguage)
                ? CampaignTitleAr
                : CampaignTitleEn;

            return this; //. to be called with From function and dealing with it like an object of DonationResponseDTO
        }
    }
}
