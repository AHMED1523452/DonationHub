
using DonationHub.Domain.Common;
using System.ComponentModel.DataAnnotations.Schema;

namespace DonationHub.Domain.Entities
{
    public class Category : SoftDeletable
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public Guid Id { get; set; }
        //. null-forgiving here is only for the EF private constructor, every other path goes through the public one
        public string NameAr { get; private set; } = null!;
        public string NameEn { get; private set; } = null!;
        public string DescriptionAr { get; private set; } = null!;
        public string DescriptionEn { get; private set; } = null!;

        public ICollection<Campaign> Campaigns { get; private set; } = new List<Campaign>();

        private Category() { }

        public Category(string nameAr, string nameEn, string descriptionAr, string descriptionEn)
            => SetDetails(nameAr, nameEn, descriptionAr, descriptionEn);

        public void Update(string nameAr, string nameEn, string descriptionAr, string descriptionEn)
            => SetDetails(nameAr, nameEn, descriptionAr, descriptionEn);

        private void SetDetails(string nameAr, string nameEn, string descriptionAr, string descriptionEn)
        {
            NameAr = Guard.Text(nameAr, nameof(nameAr));
            NameEn = Guard.Text(nameEn, nameof(nameEn));
            DescriptionAr = Guard.Text(descriptionAr, nameof(descriptionAr));
            DescriptionEn = Guard.Text(descriptionEn, nameof(descriptionEn));
        }
    }
}
