using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class SuggestionRepository : ISuggestionRepository
{
    private readonly AppDbContext _context;

    public SuggestionRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(Suggestion suggestion)
    {
        _context.Suggestions.Add(suggestion);
        await _context.SaveChangesAsync();
    }

    public async Task<(List<Suggestion> Items, int TotalCount)> GetPageAsync(SuggestionStatus? status, int page, int pageSize)
    {
        var query = _context.Suggestions.AsNoTracking();

        query = status is null
            ? query.Where(s => s.Status != SuggestionStatus.Archived)
            : query.Where(s => s.Status == status);

        var total = await query.CountAsync();

        var items = await query
            .OrderByDescending(s => s.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public Task<Suggestion?> GetByIdAsync(int id)
    {
        return _context.Suggestions.FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task SaveAsync(Suggestion suggestion)
    {
        suggestion.UpdatedAt = DateTime.Now;
        await _context.SaveChangesAsync();
    }

    public async Task<Dictionary<SuggestionStatus, int>> CountByStatusAsync()
    {
        var rows = await _context.Suggestions
            .GroupBy(s => s.Status)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync();

        return rows.ToDictionary(r => r.Key, r => r.Count);
    }
}
