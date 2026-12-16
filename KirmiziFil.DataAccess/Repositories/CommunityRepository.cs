using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public interface ICommunityRepository
{
    Task<List<CommunityApplication>> GetAsync(CommunityApplicationType? type, CommunityApplicationStatus? status);

    Task<CommunityApplication?> GetAsync(int id);

    Task<Dictionary<(CommunityApplicationType Type, CommunityApplicationStatus Status), int>> CountAsync();

    void Add(CommunityApplication application);

    void Remove(CommunityApplication application);

    Task SaveAsync();
}

public class CommunityRepository : ICommunityRepository
{
    private readonly AppDbContext _context;

    public CommunityRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<List<CommunityApplication>> GetAsync(CommunityApplicationType? type, CommunityApplicationStatus? status)
    {
        return _context.CommunityApplications.AsNoTracking()
            .Where(a => (type == null || a.Type == type) && (status == null || a.Status == status))
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public Task<CommunityApplication?> GetAsync(int id) => _context.CommunityApplications.FirstOrDefaultAsync(a => a.Id == id);

    public async Task<Dictionary<(CommunityApplicationType Type, CommunityApplicationStatus Status), int>> CountAsync()
    {
        var rows = await _context.CommunityApplications.AsNoTracking()
            .GroupBy(a => new { a.Type, a.Status })
            .Select(g => new { g.Key.Type, g.Key.Status, Count = g.Count() })
            .ToListAsync();

        return rows.ToDictionary(r => (r.Type, r.Status), r => r.Count);
    }

    public void Add(CommunityApplication application) => _context.CommunityApplications.Add(application);

    public void Remove(CommunityApplication application) => _context.CommunityApplications.Remove(application);

    public Task SaveAsync() => _context.SaveChangesAsync();
}
