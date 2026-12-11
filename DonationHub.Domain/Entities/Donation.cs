using DonationHub.Domain.Common;
using DonationHub.Domain.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace DonationHub.Domain.Entities
{
    public class Donation : SoftDeletable
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Guid Id { get; private set; }
        public Money Amount { get; private set; } = null!;
        public string Status { get; private set; } = null!;
        public DateTime? CompleteAt { get; set; }
        public string? FailureReason { get; set; }
        public string? ReceiptNumber { get; private set; }
        public string? ReceiptFileName { get; set; }
        public Guid CampaignId { get; private set; }
        [ForeignKey("CampaignId")]
        public Campaign? Campaign { get; set; }

        public bool IsPending => Status == DonationStatus.Pending.ToString();

        private Donation() { }

        public Donation(decimal donationAmount, CurrencyValues currency, Guid campaignId)
        {
            if (donationAmount is < 1.00m or > 10000.00m)
                throw new ArgumentOutOfRangeException(nameof(donationAmount), donationAmount,
                                                      "Donation amount must be between 1.00 and 10,000.00.");

            Amount = new Money(donationAmount, currency);
            CampaignId = Guard.Id(campaignId, nameof(campaignId));
            Status = DonationStatus.Pending.ToString(); //. as default value
        }

        public void MarkSucceeded(DateTime utcNow, string receiptNumber)
        {
            if (!IsPending)
                throw new InvalidOperationException("Only a pending donation can be marked as succeeded.");

            if (string.IsNullOrWhiteSpace(receiptNumber))
                throw new ArgumentException("A receipt number is required.", nameof(receiptNumber));

            if (utcNow == default)
                throw new ArgumentOutOfRangeException(nameof(utcNow), utcNow, "The completion time is required.");

            Status = DonationStatus.Succeeded.ToString();
            CompleteAt = utcNow;
            ReceiptNumber = receiptNumber.Trim();
        }
    }
}
