using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class CalendarRepository : ICalendarRepository
{
    private readonly AppDbContext _context;

    public CalendarRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<List<Workshop>> GetWorkshopsAsync(DateTime from, DateTime to, bool publishedOnly)
    {
        return _context.Workshops
            .AsNoTracking()
            .Include(w => w.Sessions.OrderBy(s => s.StartDate))
            .Where(w => !publishedOnly || w.IsPublished)
            .Where(w => w.Sessions.Any(s => s.StartDate >= from && s.StartDate < to))
            .ToListAsync();
    }

    public Task<List<Event>> GetEventsAsync(DateTime from, DateTime to, bool publishedOnly)
    {
        return _context.Events
            .AsNoTracking()
            .Where(e => !publishedOnly || e.IsPublished)
            .Where(e => e.StartDate >= from && e.StartDate < to)
            .OrderBy(e => e.StartDate)
            .ToListAsync();
    }
}
