namespace DonationHub.Configurations;

public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public const string PolicyName = "DonationHubFrontend";

    public string[] AllowedOrigins { get; set; } = [];
    public string[] AllowedMethods { get; set; } = [];
    public string[] AllowedHeaders { get; set; } = [];

    public bool IsValid()
        => HasValues(AllowedOrigins)
           && AllowedOrigins.All(IsValidOrigin) //. the vlidaiton must be true on the whole factors
           && AllowedOrigins.Distinct(StringComparer.OrdinalIgnoreCase).Count() == AllowedOrigins.Length
           && HasValues(AllowedMethods)
           && AllowedMethods.All(method => IsToken(method) && method != "*")
           && HasValues(AllowedHeaders)
           && AllowedHeaders.All(header => IsToken(header) && header != "*");

    //. valdiation on the values of the array to check if it has values and not null or empty
    private static bool HasValues(string[]? values)
        => values is { Length: > 0 } && values.All(value => !string.IsNullOrWhiteSpace(value));

    //. Validation on the origin to check if it is a valid URI and has a valid scheme (http or https) and matches the left part of the URI
    //. Checking if the url is valid and has a valid scheme (http or https) and matches the left part of the URI
    private static bool IsValidOrigin(string origin)
        => Uri.TryCreate(origin, UriKind.Absolute, out var uri)
           && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
           && string.Equals(origin, uri.GetLeftPart(UriPartial.Authority), StringComparison.OrdinalIgnoreCase);

    //. Validation on the token to check if it is a valid token (only letters, digits, and hyphens)
    private static bool IsToken(string value)
        => value.All(character => char.IsAsciiLetterOrDigit(character) || character == '-');
}
