using Microsoft.EntityFrameworkCore;
using URLShortner.Data;
using URLShortner.Model;

namespace URLShortner.Repositories
{
    public class UrlRepository : IUrlRepository
    {
        private readonly AppDbContext _db;

        public UrlRepository(AppDbContext db)
        {
            _db = db;
        }

        public async Task<UrlShortnerEntity> CreateAsync(UrlShortnerEntity entity)
        {
            _db.UrlMappings.Add(entity);
            await _db.SaveChangesAsync();
            return entity;
        }

        public async Task<UrlShortnerEntity?> GetByShortCodeAsync(string shortCode)
        {
            return await _db.UrlMappings
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.ShortCode == shortCode);
        }
    }
}
