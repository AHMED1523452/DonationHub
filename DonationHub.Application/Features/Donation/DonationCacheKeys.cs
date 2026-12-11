namespace DonationHub.Application.Features.Donation;

public static class DonationCacheKeys
{
    //. this is the default if the version is the first version of APIs 
    public static string MineListVersion(Guid donorId) => $"donations:mine:{donorId:N}:version";

    //.like override method
    //. if there is a specific version should we send we will send it here too for the cache as a cache key 
    public static string MineList(string version, Guid donorId, int page, int pageSize, string language)
        => $"donations:mine:{donorId:N}:{version}:{page}:{pageSize}:{language}";
}
