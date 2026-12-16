using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class SearchRepository : ISearchRepository
{
    private readonly AppDbContext _context;

    public SearchRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<List<SearchWorkshopRow>> GetWorkshopsAsync()
    {
        return _context.Workshops.AsNoTracking()
            .Where(w => w.IsPublished)
            .Select(w => new SearchWorkshopRow(
                w.Id, w.Kind, w.Title, w.Slug, w.Summary, w.Description, w.Instructor, w.Location, w.ImageUrl,
                w.Sessions.Min(s => (DateTime?)s.StartDate),
                w.Sessions.Max(s => (DateTime?)s.EndDate),
                w.CancelledAt != null,
                w.TitleEn, w.SummaryEn, w.DescriptionEn, w.LocationEn))
            .ToListAsync();
    }

    public Task<List<SearchEventRow>> GetEventsAsync()
    {
        return _context.Events.AsNoTracking()
            .Where(e => e.IsPublished)
            .Select(e => new SearchEventRow(
                e.Id, e.Title, e.Slug, e.Category, e.Summary, e.Description, e.Location, e.ImageUrl,
                e.StartDate, e.EndDate, e.CancelledAt != null,
                e.TitleEn, e.SummaryEn, e.DescriptionEn, e.LocationEn))
            .ToListAsync();
    }

    public Task<List<SearchPostRow>> GetPostsAsync(DateTime now)
    {
        return _context.BlogPosts.AsNoTracking()
            .Where(b => b.IsPublished && b.PublishedAt != null && b.PublishedAt <= now)
            .Select(b => new SearchPostRow(b.Title, b.Slug, b.Summary, b.Content, b.Category, b.Author, b.ImageUrl, b.PublishedAt!.Value,
                b.TitleEn, b.SummaryEn, b.ContentEn))
            .ToListAsync();
    }

    public Task<List<SearchMenuRow>> GetMenuAsync()
    {
        return _context.MenuItems.AsNoTracking()
            .Where(i => i.Category!.IsVisible)
            .OrderBy(i => i.Category!.SortOrder).ThenBy(i => i.SortOrder)
            .Select(i => new SearchMenuRow(i.CategoryId, i.Category!.Name, i.Name, i.Description, i.Ingredients, i.Price, i.IsAvailable,
                i.Category!.NameEn, i.NameEn, i.DescriptionEn, i.IngredientsEn))
            .ToListAsync();
    }

    public Task<List<SearchSecondHandRow>> GetSecondHandAsync()
    {
        return _context.SecondHandItems.AsNoTracking()
            .Where(i => i.Status == SecondHandStatus.Available || i.Status == SecondHandStatus.Reserved)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new SearchSecondHandRow(i.Id, i.Title, i.TitleEn, i.Description, i.DescriptionEn,
                i.Category, i.Size, i.Price, i.Status, i.ImageUrl))
            .ToListAsync();
    }

    public void Add(SearchLog log) => _context.SearchLogs.Add(log);

    public Task SaveAsync() => _context.SaveChangesAsync();

    public async Task<List<SearchTermRow>> GetTermsAsync(DateTime from)
    {
        return await _context.SearchLogs.AsNoTracking()
            .Where(s => s.CreatedAt >= from)
            .GroupBy(s => s.Term)
            .Select(g => new SearchTermRow(g.Key, g.Count(), g.Count(s => s.ResultCount == 0)))
            .OrderByDescending(r => r.Count)
            .Take(200)
            .ToListAsync();
    }
}
