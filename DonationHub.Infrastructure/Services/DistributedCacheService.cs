using System.Text.Json;
using DonationHub.Application.Interfaces;
using DonationHub.Application.Options;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Options;

namespace DonationHub.Infrastructure.Services;

public sealed class DistributedCacheService : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IDistributedCache cache;
    private readonly CacheOptions options;

    public DistributedCacheService(IDistributedCache cache, IOptions<CacheOptions> options)
    {
        this.cache = cache;
        this.options = options.Value;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var payload = await cache.GetStringAsync(key, cancellationToken);
        return payload is null ? default : JsonSerializer.Deserialize<T>(payload, JsonOptions);
    }

    public Task SetAsync<T>(string key, T value, CancellationToken cancellationToken = default)
    {
        var cacheOptions = new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(options.AbsoluteExpirationMinutes),
            SlidingExpiration = TimeSpan.FromMinutes(options.SlidingExpirationMinutes)
        };

        return cache.SetStringAsync(key, JsonSerializer.Serialize(value, JsonOptions), cacheOptions, cancellationToken);
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
        => cache.RemoveAsync(key, cancellationToken);
}
