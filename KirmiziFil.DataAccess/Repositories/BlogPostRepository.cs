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

    public async Task<IReadOnlyList<BlogPost>> GetLatestAsync(int count, string? category = null)
    {
        var query = _context.BlogPosts
            .AsNoTracking()
            .Where(b => b.IsPublished && b.PublishedAt != null);

        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(b => b.Category == category);
        }

        return await query
            .OrderByDescending(b => b.PublishedAt)
            .Take(count)
            .ToListAsync();
    }
}
