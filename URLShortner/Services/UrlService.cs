using Microsoft.Extensions.Caching.Distributed;
using URLShortner.Model;
using URLShortner.Repositories;

namespace URLShortner.Services
{
    public class UrlService : IUrlService
    {
        private readonly IUrlRepository _repo;
        private readonly IDistributedCache _cache;
        private readonly ILogger<UrlService> _logger;

        private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

        public UrlService(IUrlRepository repo, IDistributedCache cache, ILogger<UrlService> logger)
        {
            _repo = repo;
            _cache = cache;
            _logger = logger;
        }

        public async Task<UrlShortnerEntity> ShortenUrlAsync(string originalUrl)
        {
            string shortCode = Guid.NewGuid().ToString("N")[..8];

            var entity = new UrlShortnerEntity
            {
                OriginalUrl = originalUrl,
                ShortCode = shortCode,
                CreatedAt = DateTime.UtcNow
            };

            return await _repo.CreateAsync(entity);
        }

        public async Task<string?> GetOriginalUrlAsync(string shortCode)
        {
            string cacheKey = $"url:{shortCode}";

            // 1. Check Redis first
            try
            {
                string? cachedUrl = await _cache.GetStringAsync(cacheKey);
                if (!string.IsNullOrWhiteSpace(cachedUrl))
                {
                    _logger.LogDebug("Cache hit for {ShortCode}", shortCode);
                    return cachedUrl;
                }
            }
            catch (Exception ex)
            {
                // Redis down: log and fall through to the database
                _logger.LogWarning(ex, "Redis read failed for {ShortCode}", shortCode);
            }

            // 2. Cache miss: query the database
            var entity = await _repo.GetByShortCodeAsync(shortCode);
            var originalUrl = entity?.OriginalUrl;

            // 3. Only cache a valid hit (don't cache "not found")
            if (!string.IsNullOrWhiteSpace(originalUrl))
            {
                try
                {
                    await _cache.SetStringAsync(cacheKey, originalUrl, new DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = CacheTtl
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Redis write failed for {ShortCode}", shortCode);
                }
            }

            return originalUrl;
        }
    }
}
