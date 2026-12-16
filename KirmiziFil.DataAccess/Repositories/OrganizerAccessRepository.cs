using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public interface IOrganizerAccessRepository
{
    Task<List<OrganizerAccess>> GetForAsync(OrganizerTarget target, int targetId);

    Task<OrganizerAccess?> GetAsync(int id);

    Task<OrganizerAccess?> GetByTokenHashAsync(string tokenHash);

    /// <summary>Her erişimin gönderdiği mesaj sayısı.</summary>
    Task<Dictionary<int, int>> CountMessagesAsync(IEnumerable<int> accessIds);

    Task<int> CountMessagesSinceAsync(int accessId, DateTime since);

    void Add(OrganizerAccess access);

    void AddMessage(OrganizerMessage message);

    Task SaveAsync();
}

public class OrganizerAccessRepository : IOrganizerAccessRepository
{
    private readonly AppDbContext _context;

    public OrganizerAccessRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<List<OrganizerAccess>> GetForAsync(OrganizerTarget target, int targetId)
    {
        return _context.OrganizerAccesses.AsNoTracking()
            .Where(a => a.Target == target && a.TargetId == targetId)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public Task<OrganizerAccess?> GetAsync(int id) => _context.OrganizerAccesses.FirstOrDefaultAsync(a => a.Id == id);

    public Task<OrganizerAccess?> GetByTokenHashAsync(string tokenHash) =>
        _context.OrganizerAccesses.FirstOrDefaultAsync(a => a.TokenHash == tokenHash);

    public async Task<Dictionary<int, int>> CountMessagesAsync(IEnumerable<int> accessIds)
    {
        var ids = accessIds.ToList();

        var rows = await _context.OrganizerMessages.AsNoTracking()
            .Where(m => ids.Contains(m.OrganizerAccessId))
            .GroupBy(m => m.OrganizerAccessId)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToListAsync();

        return rows.ToDictionary(r => r.Id, r => r.Count);
    }

    public Task<int> CountMessagesSinceAsync(int accessId, DateTime since) =>
        _context.OrganizerMessages.CountAsync(m => m.OrganizerAccessId == accessId && m.CreatedAt >= since);

    public void Add(OrganizerAccess access) => _context.OrganizerAccesses.Add(access);

    public void AddMessage(OrganizerMessage message) => _context.OrganizerMessages.Add(message);

    public Task SaveAsync() => _context.SaveChangesAsync();
}
