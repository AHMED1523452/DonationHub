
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

        //.There is a validation for this property for if the status is completed or succeeded 
        //. that's meaning can't be transfered or be pending (but will be done in handler after get the existed record)
        public string Status { get; private set; } = null!;
        public DateTime? CompleteAt { get; set; }
        public string? FailureReason { get; set; }
        public decimal? ReceiptNumber { get; set; }
        public string? ReceiptFileName { get; set; }
        public Guid CampaignId { get; private set; }
        [ForeignKey("CampaignId")]
        public Campaign? Campaign { get; set; }

        private Donation() { }

        public Donation(decimal donationAmount, CurrencyValues currency, Guid campaignId)
        {
            if (donationAmount is < 1.00m or > 10000.00m)
                throw new ArgumentOutOfRangeException(nameof(donationAmount), donationAmount,
                                                      "Donation amount must be between 1.00 and 10,000.00.");

            Amount = new Money(donationAmount, currency);
            CampaignId = Guard.Id(campaignId, nameof(campaignId));
            Status = DonationStatus.Pending.ToString();
        }
    }
}
