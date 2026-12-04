using KirmiziFil.Web.Data;
using KirmiziFil.Web.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.Web.Repositories;

public class EventRepository : IEventRepository
{
    private readonly AppDbContext _context;

    public EventRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<Event>> GetUpcomingAsync(DateTime from, int count, string? category = null)
    {
        var query = _context.Events
            .AsNoTracking()
            .Where(e => e.IsPublished && e.StartDate >= from);

        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(e => e.Category == category);
        }

        return await query
            .OrderBy(e => e.StartDate)
            .Take(count)
            .ToListAsync();
    }

    public Task<bool> IsUpcomingInCategoryAsync(int id, DateTime from, string category)
    {
        return _context.Events.AnyAsync(e =>
            e.Id == id &&
            e.IsPublished &&
            e.StartDate >= from &&
            e.Category == category);
    }
}
