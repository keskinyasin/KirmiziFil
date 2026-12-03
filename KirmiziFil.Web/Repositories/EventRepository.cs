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

    public async Task<IReadOnlyList<Event>> GetUpcomingAsync(DateTime from, int count)
    {
        return await _context.Events
            .AsNoTracking()
            .Where(e => e.IsPublished && e.StartDate >= from)
            .OrderBy(e => e.StartDate)
            .Take(count)
            .ToListAsync();
    }
}
