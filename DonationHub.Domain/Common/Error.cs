namespace DonationHub.Domain.Common
{
    public class Error(string Code,
                       string Description,
                       ErrorTypes? type)
    {
        public string Code { get; } = Code;
        public string Description { get; } = Description;
        public ErrorTypes? Type { get; } = type;

        public static readonly Error None = 
                            new(string.Empty, string.Empty, null);
    }
}
