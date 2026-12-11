
using DonationHub.Domain.Common;

namespace DonationHub.Application.CustomErrors
{
    public class ValidationErrors : Error
    {
        public ValidationErrors(IReadOnlyDictionary<string, string[]> errors) 
            : base("Validation.Failed", "One or more validation errors occurred.", ErrorTypes.Validation, "ValidationFailed")
        {
            Errors = errors;
        }

        public IReadOnlyDictionary<string, string[]> Errors { get; }
    }
}
