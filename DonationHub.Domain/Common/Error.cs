namespace DonationHub.Domain.Common
{
    public class Error(string Code,
                       string Description,
                       ErrorTypes? type,
                       string? localizationKey = null,
                       object[]? messageArguments = null)
    {
        public string Code { get; } = Code;
        public string Description { get; } = Description;
        public ErrorTypes? Type { get; } = type;
        public string? LocalizationKey { get; } = localizationKey; //. that's will make it more flexible
        public object[]? MessageArguments { get; } = messageArguments;

        public static readonly Error None = 
                            new(string.Empty, string.Empty, null);
    }
}
