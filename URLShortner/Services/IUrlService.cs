using URLShortner.Model;

namespace URLShortner.Services
{
    public interface IUrlService
    {
        Task<UrlShortnerEntity> ShortenUrlAsync(string originalUrl);
        Task<string?> GetOriginalUrlAsync(string shortCode);
    }
}
