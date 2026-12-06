using KirmiziFil.DataAccess;
using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class BlogPostRepository : IBlogPostRepository
{
    private readonly AppDbContext _context;

    public BlogPostRepository(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>Yayında olan yazılar: yayınlanmış ve yayın tarihi gelmiş.</summary>
    private IQueryable<BlogPost> Published()
    {
        var now = DateTime.Now;

        return _context.BlogPosts
            .AsNoTracking()
            .Where(b => b.IsPublished && b.PublishedAt != null && b.PublishedAt <= now);
    }

    public async Task<IReadOnlyList<BlogPost>> GetLatestAsync(int count, string? category = null)
    {
        var query = Published();

        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(b => b.Category == category);
        }

        return await query
            .OrderByDescending(b => b.PublishedAt)
            .Take(count)
            .ToListAsync();
    }

    public async Task<(IReadOnlyList<BlogPost> Items, int TotalCount)> SearchAsync(
        string? search, string? category, int? year, int? month, int skip, int take)
    {
        var query = Published();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(b =>
                b.Title.Contains(term) ||
                b.Summary.Contains(term) ||
                b.Content.Contains(term));
        }

        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(b => b.Category == category);
        }

        if (year is int y && month is int m)
        {
            var start = new DateTime(y, m, 1);
            var end = start.AddMonths(1);
            query = query.Where(b => b.PublishedAt >= start && b.PublishedAt < end);
        }

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(b => b.PublishedAt)
            .Skip(skip)
            .Take(take)
            .ToListAsync();

        return (items, total);
    }

    public Task<BlogPost?> GetBySlugAsync(string slug)
    {
        return Published().FirstOrDefaultAsync(b => b.Slug == slug);
    }

    public async Task<IReadOnlyList<BlogPost>> GetRelatedAsync(int excludeId, string category, int count)
    {
        return await Published()
            .Where(b => b.Id != excludeId && b.Category == category)
            .OrderByDescending(b => b.PublishedAt)
            .Take(count)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<string>> GetCategoriesAsync()
    {
        return await Published()
            .Select(b => b.Category)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
    }

    public async Task<IReadOnlyList<(int Year, int Month, int Count)>> GetArchiveAsync()
    {
        var rows = await Published()
            .GroupBy(b => new { b.PublishedAt!.Value.Year, b.PublishedAt!.Value.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .ToListAsync();

        return rows
            .OrderByDescending(r => r.Year)
            .ThenByDescending(r => r.Month)
            .Select(r => (r.Year, r.Month, r.Count))
            .ToList();
    }

    public Task<List<BlogPost>> GetAllForAdminAsync()
    {
        return _context.BlogPosts
            .AsNoTracking()
            .OrderByDescending(b => b.PublishedAt ?? b.CreatedAt)
            .ToListAsync();
    }

    public Task<BlogPost?> GetByIdAsync(int id)
    {
        return _context.BlogPosts.FirstOrDefaultAsync(b => b.Id == id);
    }

    public Task<bool> SlugExistsAsync(string slug, int? excludeId)
    {
        return _context.BlogPosts.AnyAsync(b => b.Slug == slug && (excludeId == null || b.Id != excludeId));
    }

    public Task<List<string>> GetAllCategoriesAsync()
    {
        return _context.BlogPosts
            .Select(b => b.Category)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
    }

    public async Task AddAsync(BlogPost post)
    {
        _context.BlogPosts.Add(post);
        await _context.SaveChangesAsync();
    }

    public Task SaveAsync()
    {
        return _context.SaveChangesAsync();
    }

    public Task<int> CountPendingReviewAsync()
    {
        return _context.BlogPosts.CountAsync(b => !b.IsPublished && b.ReviewStatus == ContentReviewStatus.PendingReview);
    }

    public async Task DeleteAsync(BlogPost post)
    {
        _context.BlogPosts.Remove(post);
        await _context.SaveChangesAsync();
    }
}
