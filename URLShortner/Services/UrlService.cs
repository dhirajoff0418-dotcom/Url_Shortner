using URLShortner.Model;
using URLShortner.Repositories;

namespace URLShortner.Services
{
    public class UrlService : IUrlService
    {
        private readonly IUrlRepository _repo;

        public UrlService(IUrlRepository repo)
        {
            _repo = repo;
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
            var entity = await _repo.GetByShortCodeAsync(shortCode);
            return entity?.OriginalUrl;
        }
    }
}
