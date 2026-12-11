using System.Security.Cryptography;
using System.Text;

namespace DonationHub.Application.Features.Campaign;

public static class CampaignCacheKeys
{
    //. the sequence that will go forward on 
    public const string ListVersion = "campaigns:list:version";

    public static string MineListVersion(Guid ownerId) => $"campaigns:mine:{ownerId:N}:version";

    public static string MineList(string version, Guid ownerId, int page, int pageSize, string? searchTerm, string language)
    {
        var normalizedSearch = searchTerm?.Trim().ToUpperInvariant() ?? string.Empty;
        var searchHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalizedSearch)));
        return $"campaigns:mine:{ownerId:N}:{version}:{page}:{pageSize}:{language}:{searchHash}";
    }

    public static string Detail(Guid id, string language)
        => $"campaigns:detail:{id:N}:{language}";

    public static string List(string version, 
                              int page, 
                              int pageSize, 
                              string? searchTerm,
                              string language)
    {
        var normalizedSearch = searchTerm?.Trim().ToUpperInvariant() ?? string.Empty;
        // getting the hexa string from the bytes not from the string (string --> bytes --> hashing --> hexString)
        var searchHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalizedSearch)));

        return $"campaigns:list:{version}:{page}:{pageSize}:{language}:{searchHash}";
    }

    public static string Language(string? acceptLanguage)
        => DonationHub.Application.Features.Campaign.GetCampaignById.CampaignLocalizedResponseDTO.IsArabic(acceptLanguage)
            ? "ar"
            : "en";
}
