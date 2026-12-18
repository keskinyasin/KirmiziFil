using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public interface ISiteImageRepository
{
    Task<Dictionary<string, string>> GetAllAsync();

    Task SetAsync(string key, string url);

    /// <summary>Kaydı siler (varsayılana döner). Silinen adresi döner (yoksa null).</summary>
    Task<string?> RemoveAsync(string key);
}

public class SiteImageRepository : ISiteImageRepository
{
    private readonly AppDbContext _context;

    public SiteImageRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<Dictionary<string, string>> GetAllAsync() =>
        _context.SiteImages.AsNoTracking().ToDictionaryAsync(i => i.Key, i => i.Url);

    public async Task SetAsync(string key, string url)
    {
        var image = await _context.SiteImages.FirstOrDefaultAsync(i => i.Key == key);

        if (image is null)
        {
            _context.SiteImages.Add(new SiteImage { Key = key, Url = url, UpdatedAt = DateTime.Now });
        }
        else
        {
            image.Url = url;
            image.UpdatedAt = DateTime.Now;
        }

        await _context.SaveChangesAsync();
    }

    public async Task<string?> RemoveAsync(string key)
    {
        var image = await _context.SiteImages.FirstOrDefaultAsync(i => i.Key == key);

        if (image is null)
        {
            return null;
        }

        _context.SiteImages.Remove(image);
        await _context.SaveChangesAsync();
        return image.Url;
    }
}
