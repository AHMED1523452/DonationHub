using DonationHub.Domain.Common;
using DonationHub.Domain.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DonationHub.Domain.Entities
{
    public class Campaign : SoftDeletable
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Guid Id { get; private set; }
        public Guid OwnerId { get; private set; } //. required

        public string TitleAr { get; private set; } = null!;
        public string TitleEn { get; private set; } = null!;
        public string? DescriptionAr { get; private set; }
        public string? DescriptionEn { get; private set; }
        public Money GoalAmount { get; private set; } = null!;
        public decimal RaisedAmount { get; private set; }
        public DateTime EndDate { get; private set; }
        public string? BannerName { get; private set; }
        public string Status { get; private set; } = null!;
        [Timestamp]
        public byte[] RowVersion { get; private set; } = null!; //. will be created automatic from SQL server
        public Guid CategoryId { get; private set; }
        [ForeignKey("CategoryId")]
        public Category? Category { get; private set; }

        public ICollection<Donation> Donations { get; private set; } = new List<Donation>();

        //. a completed or expired campaign is in its final state and can't be edited anymore
        public bool IsFinalState => Status == CampaignStatus.Completed.ToString()
                                    || Status == CampaignStatus.Expired.ToString();

        private Campaign() { }

        public Campaign(string titleAr,
                        string titleEn,
                        string? descriptionAr,
                        string? descriptionEn,
                        string? bannerName,
                        decimal goalAmount,
                        CurrencyValues currency,
                        DateTime endDate,
                        Guid categoryId,
                        DateTime utcNow,
                        Guid ownerId)
        {
            SetDetails(titleAr, titleEn, descriptionAr, descriptionEn, bannerName,
                       goalAmount, currency, endDate, categoryId, utcNow, ownerId);

            RaisedAmount = 0m;
            Status = CampaignStatus.Active.ToString();
        }

        //. the campaign details are always changed through the domain so the rules are not skipped by the handlers
        public void Update(string titleAr,
                           string titleEn,
                           string? descriptionAr,
                           string? descriptionEn,
                           string? bannerName,
                           decimal goalAmount,
                           CurrencyValues currency,
                           DateTime endDate,
                           Guid categoryId,
                           DateTime utcNow,
                           Guid ownerId)
        {
            if (IsFinalState)
                throw new InvalidOperationException("A campaign in a final state can't be modified.");

            SetDetails(titleAr, titleEn, descriptionAr, descriptionEn, bannerName,
                       goalAmount, currency, endDate, categoryId, utcNow, ownerId);
        }

        //. donations raise the collected amount, and a campaign that reaches its goal is completed
        public void RecordDonation(decimal amount)
        {
            if (amount <= 0)
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Donation amount must be greater than 0.");

            RaisedAmount += amount;

            if (!IsFinalState && RaisedAmount >= GoalAmount.Amount)
                ChangeStatus(CampaignStatus.Completed);
        }

        //. used by the donations and payments flow when the campaign is completed or expired
        public void ChangeStatus(CampaignStatus status)
        {
            //. best practice
            if (!Enum.IsDefined(status))
                throw new ArgumentOutOfRangeException(nameof(status), status, "Campaign status is not supported.");

            Status = status.ToString();
        }


        private void SetDetails(string titleAr,
                                string titleEn,
                                string? descriptionAr,
                                string? descriptionEn,
                                string? bannerName,
                                decimal goalAmount,
                                CurrencyValues currency,
                                DateTime endDate,
                                Guid categoryId,
                                DateTime utcNow,
                                Guid ownerId)
        {
            TitleAr = Guard.Text(titleAr, nameof(titleAr));
            TitleEn = Guard.Text(titleEn, nameof(titleEn));
            DescriptionAr = string.IsNullOrWhiteSpace(descriptionAr) ? null : descriptionAr.Trim();
            DescriptionEn = string.IsNullOrWhiteSpace(descriptionEn) ? null : descriptionEn.Trim();
            BannerName = string.IsNullOrWhiteSpace(bannerName) ? null : bannerName.Trim();

            if (goalAmount < RaisedAmount)
                throw new ArgumentOutOfRangeException(nameof(goalAmount), goalAmount,
                                                      "The goal amount can't be lower than the amount already raised.");

            GoalAmount = new Money(goalAmount, currency);

            EndDate = endDate <= utcNow
                ? throw new ArgumentOutOfRangeException(nameof(endDate), endDate, "The campaign end date must be in the future.")
                : endDate;

            CategoryId = Guard.Id(categoryId, nameof(categoryId));
            OwnerId = Guard.Id(ownerId, nameof(ownerId));
        }
    }
}
