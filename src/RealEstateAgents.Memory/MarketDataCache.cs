using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace RealEstateAgents.Memory;

/// <summary>
/// Cache for market data to reduce API calls and improve performance.
/// </summary>
public class MarketDataCache
{
    private readonly IMemoryCache _cache;
    private readonly IDistributedCache? _distributedCache;
    private readonly ILogger _logger;
    private readonly TimeSpan _defaultTtl = TimeSpan.FromHours(6);

    public MarketDataCache(
        IMemoryCache cache,
        ILogger<MarketDataCache> logger,
        IDistributedCache? distributedCache = null)
    {
        _cache = cache;
        _logger = logger;
        _distributedCache = distributedCache;
    }

    /// <summary>
    /// Get or add market data to the cache.
    /// </summary>
    public async Task<T> GetOrCreateAsync<T>(
        string key,
        Func<Task<T>> factory,
        TimeSpan? ttl = null,
        CancellationToken cancellationToken = default) where T : class
    {
        var cacheKey = $"market:{key.ToLowerInvariant()}";
        var effectiveTtl = ttl ?? _defaultTtl;

        // Try memory cache first
        if (_cache.TryGetValue(cacheKey, out T? cached))
        {
            _logger.LogDebug("Cache hit for {Key}", cacheKey);
            return cached!;
        }

        // Try distributed cache if available
        if (_distributedCache != null)
        {
            var distributed = await _distributedCache.GetStringAsync(cacheKey, cancellationToken);
            if (distributed != null)
            {
                var deserialized = System.Text.Json.JsonSerializer.Deserialize<T>(distributed);
                if (deserialized != null)
                {
                    // Populate memory cache
                    _cache.Set(cacheKey, deserialized, effectiveTtl);
                    return deserialized;
                }
            }
        }

        // Fetch from source
        _logger.LogDebug("Cache miss for {Key}, fetching from source", cacheKey);
        var fresh = await factory();

        // Cache in memory
        _cache.Set(cacheKey, fresh, effectiveTtl);

        // Cache in distributed store if available
        if (_distributedCache != null)
        {
            var serialized = System.Text.Json.JsonSerializer.Serialize(fresh);
            await _distributedCache.SetStringAsync(
                cacheKey,
                serialized,
                new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = effectiveTtl
                },
                cancellationToken);
        }

        return fresh;
    }

    /// <summary>
    /// Invalidate cache for a specific key.
    /// </summary>
    public void Invalidate(string key)
    {
        var cacheKey = $"market:{key.ToLowerInvariant()}";
        _cache.Remove(cacheKey);
        _logger.LogDebug("Invalidated cache for {Key}", cacheKey);
    }

    /// <summary>
    /// Clear all cached market data.
    /// </summary>
    public void ClearAll()
    {
        if (_cache is MemoryCache memoryCache)
        {
            memoryCache.Compact(1.0);
        }
        _logger.LogInformation("Cleared all market data cache");
    }
}
