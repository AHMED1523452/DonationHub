using DonationHub.Domain.Common;

namespace DonationHub.Domain.CustomErrors
{
    public static class CampaignErrorMessages
    {
        public static readonly Error NotFound = new("Campaign.NotFound", "Campaign not found.", ErrorTypes.NotFound, "CampaignNotFound");
        public static readonly Error AlreadyExists = new("Campaign.Conflict", "A campaign with the same Arabic or English title already exists.", ErrorTypes.Conflict, "CampaignAlreadyExists");
        public static readonly Error CannotBeDeleted = new("Campaign.Conflict", "This campaign has donations and cannot be deleted.", ErrorTypes.Conflict, "CampaignCannotBeDeleted");
        public static readonly Error EndDateInPast = new("Campaign.EndDateInPast", "The campaign end date must be in the future.", ErrorTypes.Validation, "CampaignEndDateInPast");
        public static readonly Error GoalBelowRaised = new("Campaign.GoalBelowRaised", "The goal amount can't be lower than the amount already raised.", ErrorTypes.Validation, "CampaignGoalBelowRaised");
        public static readonly Error NotActive = new("Campaign.NotActive", "A campaign in a final state can't be modified.", ErrorTypes.Conflict, "CampaignNotActive");
        public static readonly Error ConcurrencyConflict = new("Campaign.ConcurrencyConflict", "The campaign was modified by another request. Reload it and try again.", ErrorTypes.Conflict, "CampaignConcurrencyConflict");
        public static readonly Error NotAcceptingDonations = new("Campaign.NotActive", "This campaign is not active or its end date has passed.", ErrorTypes.Conflict, "CampaignNotAcceptingDonations");
    }
}
