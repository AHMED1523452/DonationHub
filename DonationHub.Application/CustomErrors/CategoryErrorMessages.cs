using DonationHub.Domain.Common;

namespace DonationHub.Domain.CustomErrors
{
    public static class CategoryErrorMessages
    {
        public static readonly Error NotFound = new("Category.NotFound", "Category not found.", ErrorTypes.NotFound);
        public static readonly Error AlreadyExists = new("Category.Conflict", "A category with the same Arabic or English name already exists.", ErrorTypes.Conflict);
        public static readonly Error CannotBeDeactivated = new("Category.Conflict", "This category is linked to campaigns and cannot be deactivated.", ErrorTypes.Conflict);
        public static readonly Error HasCampaigns = new("Category.HasCampaigns", "This category is linked to campaigns and cannot be deleted.", ErrorTypes.Conflict);
    }
}
