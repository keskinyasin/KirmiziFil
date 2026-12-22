using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class CashRepository : ICashRepository
{
    private readonly AppDbContext _context;

    public CashRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<List<CashPeriod>> GetPeriodsAsync()
    {
        return _context.CashPeriods
            .Include(p => p.Shares)
            .OrderBy(p => p.StartDate)
            .ToListAsync();
    }

    public Task<CashPeriod?> GetPeriodAsync(int id)
    {
        return _context.CashPeriods.Include(p => p.Shares).FirstOrDefaultAsync(p => p.Id == id);
    }

    public Task<CashPeriod?> GetPeriodForDateAsync(DateTime date)
    {
        var day = date.Date;
        return _context.CashPeriods.Include(p => p.Shares)
            .FirstOrDefaultAsync(p => p.StartDate <= day && p.EndDate >= day);
    }

    public Task<CashPeriod?> GetPreviousPeriodAsync(DateTime start)
    {
        return _context.CashPeriods
            .Where(p => p.EndDate < start.Date)
            .OrderByDescending(p => p.StartDate)
            .FirstOrDefaultAsync();
    }

    public Task<CashPeriod?> GetNextPeriodAsync(DateTime end)
    {
        return _context.CashPeriods
            .Where(p => p.StartDate > end.Date)
            .OrderBy(p => p.StartDate)
            .FirstOrDefaultAsync();
    }

    public Task<bool> AnyPeriodOverlapsAsync(DateTime start, DateTime end)
    {
        return _context.CashPeriods.AnyAsync(p => p.StartDate <= end.Date && p.EndDate >= start.Date);
    }

    public void Add(CashPeriod period) => _context.CashPeriods.Add(period);

    public Task<List<CashEntry>> GetEntriesAsync(DateTime from, DateTime to)
    {
        return _context.CashEntries.AsNoTracking()
            .Include(e => e.Category)
            .Where(e => e.Date >= from.Date && e.Date <= to.Date)
            .OrderBy(e => e.Date).ThenBy(e => e.Id)
            .ToListAsync();
    }

    public Task<List<CashEntry>> GetEntriesForUpdateAsync(DateTime from, DateTime to)
    {
        return _context.CashEntries
            .Include(e => e.Category)
            .Where(e => e.Date >= from.Date && e.Date <= to.Date)
            .OrderBy(e => e.Date).ThenBy(e => e.Id)
            .ToListAsync();
    }

    public Task<bool> EntryExistsAsync(int id) => _context.CashEntries.AnyAsync(e => e.Id == id);

    public Task<CashEntry?> GetEntryAsync(int id)
    {
        return _context.CashEntries.Include(e => e.Category).FirstOrDefaultAsync(e => e.Id == id);
    }

    public Task<int> CountEntriesAsync(DateTime from, DateTime to)
    {
        return _context.CashEntries.CountAsync(e => e.Date >= from.Date && e.Date <= to.Date);
    }

    public async Task<List<string>> GetRecentDescriptionsAsync(int take)
    {
        var since = DateTime.Today.AddDays(-120);

        return await _context.CashEntries.AsNoTracking()
            .Where(e => e.Date >= since)
            .GroupBy(e => e.Description)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .Take(take)
            .ToListAsync();
    }

    public void Add(CashEntry entry) => _context.CashEntries.Add(entry);

    public void AddRange(IEnumerable<CashEntry> entries) => _context.CashEntries.AddRange(entries);

    public void Remove(CashEntry entry) => _context.CashEntries.Remove(entry);

    public Task<List<CashCategory>> GetCategoriesAsync()
    {
        return _context.CashCategories.OrderBy(c => c.Type).ThenBy(c => c.SortOrder).ThenBy(c => c.Id).ToListAsync();
    }

    public void Add(CashCategory category) => _context.CashCategories.Add(category);

    public Task<List<CashShareholder>> GetShareholdersAsync()
    {
        return _context.CashShareholders.OrderBy(s => s.SortOrder).ThenBy(s => s.Id).ToListAsync();
    }

    public void Add(CashShareholder shareholder) => _context.CashShareholders.Add(shareholder);

    public void Remove(CashShareholder shareholder) => _context.CashShareholders.Remove(shareholder);

    public void RemoveShares(IEnumerable<CashPeriodShare> shares) => _context.CashPeriodShares.RemoveRange(shares);

    public async Task<CashSettings> GetSettingsAsync()
    {
        var settings = await _context.CashSettingsRows.OrderBy(s => s.Id).FirstOrDefaultAsync();

        if (settings is null)
        {
            settings = new CashSettings();
            _context.CashSettingsRows.Add(settings);
        }

        return settings;
    }

    public void Add(CashLog log) => _context.CashLogs.Add(log);

    public Task<List<CashLog>> GetLogsAsync(int? periodId, int take)
    {
        return _context.CashLogs.AsNoTracking()
            .Where(l => periodId == null || l.PeriodId == periodId)
            .OrderByDescending(l => l.CreatedAt).ThenByDescending(l => l.Id)
            .Take(take)
            .ToListAsync();
    }

    public async Task<Dictionary<int, string>> GetUserNamesAsync(IEnumerable<int> userIds)
    {
        var ids = userIds.Distinct().ToList();

        // 0: Google tablodan gelen değişiklik (kişi yok)
        var names = ids.Count == 0
            ? new Dictionary<int, string>()
            : await _context.Users.AsNoTracking()
                .Where(u => ids.Contains(u.Id))
                .ToDictionaryAsync(u => u.Id, u => string.IsNullOrWhiteSpace(u.DisplayName) ? (u.Email ?? "") : u.DisplayName);

        names[0] = "Google tablo";
        return names;
    }

    public Task SaveAsync() => _context.SaveChangesAsync();
}
