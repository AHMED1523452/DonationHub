
using DonationHub.Domain.Common;
using DonationHub.Domain.Enums;
using System.ComponentModel.DataAnnotations.Schema;

namespace DonationHub.Domain.Entities
{
    public class PaymentAttempt : SoftDeletable
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Guid Id { get; private set; }
        public string StripeCheckoutSessionId { get; private set; } = null!;
        public string? StripePaymentIntentId { get; private set; }
        public Money Amount { get; private set; } = null!;
        public string Status { get; private set; } = null!;
        public string? FailureCode { get; private set; }

        public Guid DonationId { get; private set; }
        [ForeignKey("DonationId")]
        public Donation? Donation { get; private set; }

        private PaymentAttempt() { }

        public PaymentAttempt(string checkoutSessionId, decimal amount, CurrencyValues currency, Guid donationId)
        {
            StripeCheckoutSessionId = Guard.Text(checkoutSessionId, nameof(checkoutSessionId));

            Amount = new Money(amount, currency);

            DonationId = Guard.Id(donationId, nameof(donationId));

            Status = PaymentAttemptStatus.Created.ToString();
        }
    }
}
