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

            var created = await _repo.CreateAsync(entity);
            _logger.LogInformation("Created short code {ShortCode} for {OriginalUrl}", shortCode, originalUrl);
            return created;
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
                    _logger.LogInformation("Cache HIT for {ShortCode} (served from Redis)", shortCode);
                    return cachedUrl;
                }

                _logger.LogInformation("Cache MISS for {ShortCode}", shortCode);
            }
            catch (Exception ex)
            {
                // Redis down: log and fall through to the database
                _logger.LogWarning(ex, "Redis read failed for {ShortCode}, falling back to DB", shortCode);
            }

            // 2. Cache miss: query the database
            var entity = await _repo.GetByShortCodeAsync(shortCode);
            var originalUrl = entity?.OriginalUrl;

            if (string.IsNullOrWhiteSpace(originalUrl))
            {
                // Don't cache "not found"
                _logger.LogInformation("ShortCode {ShortCode} not found in DB", shortCode);
                return null;
            }

            _logger.LogInformation("Loaded {ShortCode} from DB", shortCode);

            // 3. Populate the cache
            try
            {
                await _cache.SetStringAsync(cacheKey, originalUrl, new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = CacheTtl
                });
                _logger.LogInformation("Cached {ShortCode} in Redis for {Ttl} minutes", shortCode, CacheTtl.TotalMinutes);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Redis write failed for {ShortCode}", shortCode);
            }

            return originalUrl;
        }
    }
}