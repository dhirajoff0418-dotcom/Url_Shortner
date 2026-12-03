using URLShortner.Model;

namespace URLShortner.Repositories
{
    public interface IUrlRepository
    {
        Task<UrlShortnerEntity> CreateAsync(UrlShortnerEntity entity);
        Task<UrlShortnerEntity?> GetByShortCodeAsync(string shortCode);
    }
}
