using KirmiziFil.Web.Data;
using KirmiziFil.Web.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.Web.Repositories;

public class BlogPostRepository : IBlogPostRepository
{
    private readonly AppDbContext _context;

    public BlogPostRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<BlogPost>> GetLatestAsync(int count)
    {
        return await _context.BlogPosts
            .AsNoTracking()
            .Where(b => b.IsPublished && b.PublishedAt != null)
            .OrderByDescending(b => b.PublishedAt)
            .Take(count)
            .ToListAsync();
    }
}
