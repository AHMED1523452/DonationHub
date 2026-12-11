using DonationHub.Domain.Common;

namespace DonationHub.Domain.CustomErrors
{
    public static class DonationErrorMessages
    {
        public static readonly Error NotFound = new("Donation.NotFound", "Donation not found.", ErrorTypes.NotFound, "DonationNotFound");
        public static readonly Error InvalidState = new("Donation.InvalidState", "Only a pending donation can be marked as succeeded.", ErrorTypes.Conflict, "DonationInvalidState");

        //. if the client sent value greater than the expected max amount 
        public static Error AmountOutOfRange(decimal minAmount, decimal maxAmount)
            => new("Donation.AmountOutOfRange",
                   $"The donation amount must be between {minAmount:0.00} and {maxAmount:N2}.",
                   ErrorTypes.UnProcessableEntity,
                   "DonationAmountOutOfRange",
                   [minAmount, maxAmount]);
    }
}
