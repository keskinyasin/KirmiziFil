using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class VisitorRepository : IVisitorRepository
{
    private readonly AppDbContext _context;

    public VisitorRepository(AppDbContext context)
    {
        _context = context;
    }

    public Task<VisitorDevice?> GetDeviceAsync(string endpoint)
    {
        return _context.VisitorDevices
            .Include(d => d.Links)
            .FirstOrDefaultAsync(d => d.Endpoint == endpoint);
    }

    public async Task AddDeviceAsync(VisitorDevice device)
    {
        _context.VisitorDevices.Add(device);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteDeviceAsync(VisitorDevice device)
    {
        _context.VisitorDevices.Remove(device);
        await _context.SaveChangesAsync();
    }

    public Task SaveAsync()
    {
        return _context.SaveChangesAsync();
    }

    public Task<List<VisitorDevice>> GetDevicesForAsync(bool isEvent, int activityId, string email)
    {
        return _context.VisitorDevices
            .Where(d => d.Email == email
                || d.Links.Any(l => l.IsEvent == isEvent && l.ActivityId == activityId && l.Email == email))
            .ToListAsync();
    }

    public Task<List<Workshop>> GetWorkshopsStartingAsync(DateTime from, DateTime to)
    {
        return _context.Workshops
            .AsSplitQuery()
            .Include(w => w.Sessions)
            .Include(w => w.Registrations.Where(r => r.Status == RegistrationStatus.Confirmed))
            .Where(w => w.IsPublished && w.CancelledAt == null)
            .Where(w => w.Sessions.Any(s => s.StartDate >= from && s.StartDate <= to))
            .ToListAsync();
    }

    public Task<List<Event>> GetEventsStartingAsync(DateTime from, DateTime to)
    {
        return _context.Events
            .Include(e => e.Registrations.Where(r => r.Status == RegistrationStatus.Confirmed))
            .Where(e => e.IsPublished && e.CancelledAt == null)
            .Where(e => e.StartDate >= from && e.StartDate <= to)
            .ToListAsync();
    }

    public async Task<HashSet<string>> GetSentRemindersAsync(bool isEvent, IEnumerable<int> registrationIds)
    {
        var ids = registrationIds.Distinct().ToList();

        if (ids.Count == 0)
        {
            return new HashSet<string>();
        }

        var rows = await _context.ReminderLogs
            .Where(r => r.IsEvent == isEvent && ids.Contains(r.RegistrationId))
            .Select(r => new { r.RegistrationId, r.SessionId, r.Kind })
            .ToListAsync();

        return rows.Select(r => $"{r.RegistrationId}|{r.SessionId}|{r.Kind}").ToHashSet();
    }

    public async Task<bool> TryAddReminderLogAsync(ReminderLog log)
    {
        var entry = _context.ReminderLogs.Add(log);

        try
        {
            await _context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateException)
        {
            // Başka bir çalışma aynı hatırlatmayı kaydetmiş (benzersiz indeks)
            entry.State = EntityState.Detached;
            return false;
        }
    }

    public Task<List<WorkshopRegistration>> GetWorkshopRegistrationsAsync(string email)
    {
        return _context.WorkshopRegistrations
            .AsSplitQuery()
            .Include(r => r.Workshop)
            .ThenInclude(w => w!.Sessions)
            .Where(r => r.Email == email && r.Workshop!.IsPublished)
            .OrderByDescending(r => r.CreatedAt)
            .Take(100)
            .ToListAsync();
    }

    public Task<List<EventRegistration>> GetEventRegistrationsAsync(string email)
    {
        return _context.EventRegistrations
            .Include(r => r.Event)
            .Where(r => r.Email == email && r.Event!.IsPublished)
            .OrderByDescending(r => r.CreatedAt)
            .Take(100)
            .ToListAsync();
    }
}
