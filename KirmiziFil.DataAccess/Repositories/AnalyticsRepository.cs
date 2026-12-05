using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class AnalyticsRepository : IAnalyticsRepository
{
    private readonly AppDbContext _context;

    public AnalyticsRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddPageViewAsync(PageView pageView)
    {
        _context.PageViews.Add(pageView);
        await _context.SaveChangesAsync();
    }

    public async Task AddClickAsync(ClickEvent click)
    {
        _context.ClickEvents.Add(click);
        await _context.SaveChangesAsync();
    }

    public async Task<List<DailyTrafficRow>> GetDailyTrafficAsync(DateTime from)
    {
        var rows = await Views(from)
            .GroupBy(p => p.CreatedAt.Date)
            .Select(g => new
            {
                Date = g.Key,
                PageViews = g.Count(),
                Visitors = g.Select(p => p.VisitorHash).Distinct().Count()
            })
            .ToListAsync();

        return rows
            .OrderBy(r => r.Date)
            .Select(r => new DailyTrafficRow(r.Date, r.PageViews, r.Visitors))
            .ToList();
    }

    public async Task<(int PageViews, int Visitors)> GetTotalsAsync(DateTime from)
    {
        var views = await Views(from).CountAsync();
        var visitors = await Views(from).Select(p => p.VisitorHash).Distinct().CountAsync();
        return (views, visitors);
    }

    public async Task<List<CountRow>> GetTopPagesAsync(DateTime from, int take)
    {
        var rows = await Views(from)
            .GroupBy(p => p.Path)
            .Select(g => new { g.Key, Count = g.Count(), Visitors = g.Select(p => p.VisitorHash).Distinct().Count() })
            .OrderByDescending(r => r.Count)
            .Take(take)
            .ToListAsync();

        return rows.Select(r => new CountRow(r.Key, r.Count, r.Visitors)).ToList();
    }

    public async Task<List<CountRow>> GetPagesByPrefixAsync(DateTime from, string prefix, int take)
    {
        var rows = await Views(from)
            .Where(p => p.Path.StartsWith(prefix))
            .GroupBy(p => p.Path)
            .Select(g => new { g.Key, Count = g.Count(), Visitors = g.Select(p => p.VisitorHash).Distinct().Count() })
            .OrderByDescending(r => r.Visitors)
            .Take(take)
            .ToListAsync();

        return rows.Select(r => new CountRow(r.Key, r.Count, r.Visitors)).ToList();
    }

    public async Task<List<CountRow>> GetSourcesAsync(DateTime from)
    {
        var rows = await Views(from)
            .GroupBy(p => p.Source)
            .Select(g => new { g.Key, Count = g.Count(), Visitors = g.Select(p => p.VisitorHash).Distinct().Count() })
            .ToListAsync();

        return rows
            .OrderByDescending(r => r.Visitors)
            .Select(r => new CountRow(r.Key, r.Count, r.Visitors))
            .ToList();
    }

    public async Task<List<CountRow>> GetDevicesAsync(DateTime from)
    {
        var rows = await Views(from)
            .GroupBy(p => p.Device)
            .Select(g => new { g.Key, Count = g.Count(), Visitors = g.Select(p => p.VisitorHash).Distinct().Count() })
            .ToListAsync();

        return rows
            .OrderByDescending(r => r.Visitors)
            .Select(r => new CountRow(r.Key.ToString(), r.Count, r.Visitors))
            .ToList();
    }

    public async Task<List<CountRow>> GetClicksAsync(DateTime from)
    {
        var rows = await _context.ClickEvents
            .AsNoTracking()
            .Where(c => c.CreatedAt >= from)
            .GroupBy(c => c.Name)
            .Select(g => new { g.Key, Count = g.Count(), Visitors = g.Select(c => c.VisitorHash).Distinct().Count() })
            .ToListAsync();

        return rows
            .OrderByDescending(r => r.Count)
            .Select(r => new CountRow(r.Key, r.Count, r.Visitors))
            .ToList();
    }

    public async Task<SiteTotalsRow> GetSiteTotalsAsync(DateTime from)
    {
        var workshop = await _context.WorkshopRegistrations
            .Where(r => r.CreatedAt >= from)
            .GroupBy(r => r.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync();

        var events = await _context.EventRegistrations
            .Where(r => r.CreatedAt >= from)
            .GroupBy(r => r.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync();

        int Of<T>(IEnumerable<T> rows, Func<T, RegistrationStatus> key, Func<T, int> count, RegistrationStatus status) =>
            rows.Where(r => key(r) == status).Sum(count);

        return new SiteTotalsRow(
            NewsletterTotal: await _context.NewsletterSubscribers.CountAsync(),
            NewsletterNew: await _context.NewsletterSubscribers.CountAsync(s => s.CreatedAt >= from),
            WorkshopConfirmed: Of(workshop, r => r.Key, r => r.Count, RegistrationStatus.Confirmed),
            WorkshopWaitlisted: Of(workshop, r => r.Key, r => r.Count, RegistrationStatus.Waitlisted),
            EventConfirmed: Of(events, r => r.Key, r => r.Count, RegistrationStatus.Confirmed),
            EventWaitlisted: Of(events, r => r.Key, r => r.Count, RegistrationStatus.Waitlisted),
            RepairRequests: await _context.RepairRequests.CountAsync(r => r.CreatedAt >= from));
    }

    public Task<Dictionary<string, string>> GetBlogTitlesAsync(IReadOnlyCollection<string> slugs)
    {
        return _context.BlogPosts
            .AsNoTracking()
            .Where(b => slugs.Contains(b.Slug))
            .ToDictionaryAsync(b => b.Slug, b => b.Title);
    }

    private IQueryable<PageView> Views(DateTime from)
    {
        return _context.PageViews.AsNoTracking().Where(p => p.CreatedAt >= from);
    }
}
