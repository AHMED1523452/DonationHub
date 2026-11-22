namespace DonationHub.Domain.Common
{
    //. Shared guard clauses used by the entity constructors
    internal static class Guard
    {
        public static string Text(string? value, string parameterName) =>
            string.IsNullOrWhiteSpace(value)
                ? throw new ArgumentException("A value is required.", parameterName)
                : value.Trim();

        public static Guid Id(Guid value, string parameterName) =>
            value == Guid.Empty
                ? throw new ArgumentException("A non-empty identifier is required.", parameterName)
                : value;
    }
}
