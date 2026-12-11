namespace DonationHub.Application.Options;

public sealed class CacheOptions
{
    public const string SectionName = "Cache";

    public string Provider { get; init; } = "Memory";
    public string? RedisConnection { get; init; }
    public string InstanceName { get; init; } = "DonationHub:";
    public int AbsoluteExpirationMinutes { get; init; } = 10;
    public int SlidingExpirationMinutes { get; init; } = 2;
}
