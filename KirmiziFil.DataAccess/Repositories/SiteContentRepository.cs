using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class SiteContentRepository : ISiteContentRepository
{
    private readonly AppDbContext _context;

    public SiteContentRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<List<SiteContent>> GetAllAsync()
    {
        return _context.SiteContents.AsNoTracking().ToListAsync();
    }

    public async Task UpsertAsync(string key, string value)
    {
        var existing = await _context.SiteContents.FirstOrDefaultAsync(c => c.Key == key);

        if (existing is null)
        {
            _context.SiteContents.Add(new SiteContent { Key = key, Value = value });
        }
        else
        {
            existing.Value = value;
            existing.UpdatedAt = DateTime.Now;
        }

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(string key)
    {
        await _context.SiteContents.Where(c => c.Key == key).ExecuteDeleteAsync();
    }
}
