
namespace DonationHub.Application.Features.Category.GetCategoryById
{
    public class CategoryResponseDTO
    {
        public Guid Id { get; set; }
        public string NameAr { get; set; } = string.Empty;
        public string NameEn { get; set; } = string.Empty;
        public string DescriptionAr { get; set; } = string.Empty;
        public string DescriptionEn { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public int CampaignsCount { get; set; }
        public DateTimeOffset CreatedAt { get; set; }
    }
}
