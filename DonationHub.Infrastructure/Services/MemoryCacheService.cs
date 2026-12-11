using DonationHub.Application.Interfaces;
using DonationHub.Application.Options;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace DonationHub.Infrastructure.Services;

public sealed class MemoryCacheService : ICacheService
{
    private readonly IMemoryCache cache;
    private readonly CacheOptions options;

    public MemoryCacheService(IMemoryCache cache, 
                              IOptions<CacheOptions> options)
    {
        this.cache = cache;
        this.options = options.Value;
    }

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
        => Task.FromResult(cache.TryGetValue(key, out T? value) ? value : default);

    public Task SetAsync<T>(string key, T value, CancellationToken cancellationToken = default)
    {
        var cacheOptions = new MemoryCacheEntryOptions
        {
            //. the time for the expiration after setting the time 
            //. (Sliding) the time that will be reseted after each call for the same data 
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(options.AbsoluteExpirationMinutes),
            SlidingExpiration = TimeSpan.FromMinutes(options.SlidingExpirationMinutes)
        };

        cache.Set(key, value, cacheOptions);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        cache.Remove(key);
        return Task.CompletedTask;
    }
}
