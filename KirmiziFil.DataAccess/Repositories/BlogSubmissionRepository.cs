using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public interface IBlogSubmissionRepository
{
    Task AddAsync(BlogSubmission submission);

    /// <summary>status null: reddedilenler hariç hepsi.</summary>
    Task<List<BlogSubmission>> GetAllAsync(BlogSubmissionStatus? status);

    Task<BlogSubmission?> GetByIdAsync(int id);

    Task<BlogSubmission?> GetByBlogPostIdAsync(int blogPostId);

    Task SaveAsync(BlogSubmission submission);

    Task DeleteAsync(BlogSubmission submission);

    Task<Dictionary<BlogSubmissionStatus, int>> CountByStatusAsync();
}

public class BlogSubmissionRepository : IBlogSubmissionRepository
{
    private readonly AppDbContext _context;

    public BlogSubmissionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(BlogSubmission submission)
    {
        _context.BlogSubmissions.Add(submission);
        await _context.SaveChangesAsync();
    }

    public Task<List<BlogSubmission>> GetAllAsync(BlogSubmissionStatus? status)
    {
        var query = _context.BlogSubmissions.AsNoTracking();

        query = status is null
            ? query.Where(s => s.Status != BlogSubmissionStatus.Rejected)
            : query.Where(s => s.Status == status);

        return query.OrderByDescending(s => s.CreatedAt).Take(200).ToListAsync();
    }

    public Task<BlogSubmission?> GetByIdAsync(int id) =>
        _context.BlogSubmissions.FirstOrDefaultAsync(s => s.Id == id);

    public Task<BlogSubmission?> GetByBlogPostIdAsync(int blogPostId) =>
        _context.BlogSubmissions.FirstOrDefaultAsync(s => s.BlogPostId == blogPostId);

    public async Task SaveAsync(BlogSubmission submission)
    {
        submission.UpdatedAt = DateTime.Now;
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(BlogSubmission submission)
    {
        _context.BlogSubmissions.Remove(submission);
        await _context.SaveChangesAsync();
    }

    public async Task<Dictionary<BlogSubmissionStatus, int>> CountByStatusAsync()
    {
        var rows = await _context.BlogSubmissions
            .GroupBy(s => s.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync();

        return rows.ToDictionary(r => r.Key, r => r.Count);
    }
}
