namespace DonationHub.Application.Options
{
    public sealed class DonationOptions
    {
        public const string SectionName = "DonationOptions";

        public decimal MinAmount { get; set; } = 1.00m;
        public decimal MaxAmount { get; set; } = 10000.00m;
    }
}
