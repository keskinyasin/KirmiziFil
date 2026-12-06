using System.Data;
using KirmiziFil.DataAccess;
using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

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

    public Task<Event?> GetBySlugAsync(string slug)
    {
        return _context.Events
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.IsPublished && e.Slug == slug);
    }

    public async Task<Dictionary<int, int>> GetConfirmedCountsAsync(IEnumerable<int> eventIds)
    {
        var ids = eventIds.ToList();

        return await _context.EventRegistrations
            .Where(r => ids.Contains(r.EventId) && r.Status == RegistrationStatus.Confirmed)
            .GroupBy(r => r.EventId)
            .Select(g => new { EventId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.EventId, x => x.Count);
    }

    public Task<bool> HasActiveRegistrationAsync(int eventId, string email)
    {
        return _context.EventRegistrations.AnyAsync(r =>
            r.EventId == eventId &&
            r.Email == email &&
            r.Status != RegistrationStatus.Cancelled);
    }

    public async Task<RegistrationStatus> AddRegistrationAsync(EventRegistration registration, int? capacity)
    {
        if (capacity is null)
        {
            registration.Status = RegistrationStatus.Confirmed;
            _context.EventRegistrations.Add(registration);
            await _context.SaveChangesAsync();
            return registration.Status;
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var confirmedCount = await _context.EventRegistrations.CountAsync(r =>
            r.EventId == registration.EventId &&
            r.Status == RegistrationStatus.Confirmed);

        registration.Status = confirmedCount < capacity
            ? RegistrationStatus.Confirmed
            : RegistrationStatus.Waitlisted;

        _context.EventRegistrations.Add(registration);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return registration.Status;
    }

    public Task<List<Event>> GetAllForAdminAsync()
    {
        return _context.Events
            .AsNoTracking()
            .OrderByDescending(e => e.StartDate)
            .ToListAsync();
    }

    public Task<Event?> GetByIdAsync(int id)
    {
        return _context.Events.FirstOrDefaultAsync(e => e.Id == id);
    }

    public Task<bool> SlugExistsAsync(string slug, int? excludeId)
    {
        return _context.Events.AnyAsync(e => e.Slug == slug && (excludeId == null || e.Id != excludeId));
    }

    public Task<List<string>> GetAllCategoriesAsync()
    {
        return _context.Events
            .Select(e => e.Category)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();
    }

    public async Task<Dictionary<int, RegistrationCounts>> GetRegistrationCountsAsync(IEnumerable<int> eventIds)
    {
        var ids = eventIds.ToList();

        var rows = await _context.EventRegistrations
            .Where(r => ids.Contains(r.EventId) && r.Status != RegistrationStatus.Cancelled)
            .GroupBy(r => new { r.EventId, r.Status })
            .Select(g => new { g.Key.EventId, g.Key.Status, Count = g.Count() })
            .ToListAsync();

        return rows
            .GroupBy(r => r.EventId)
            .ToDictionary(
                g => g.Key,
                g => new RegistrationCounts(
                    g.Where(r => r.Status == RegistrationStatus.Confirmed).Sum(r => r.Count),
                    g.Where(r => r.Status == RegistrationStatus.Waitlisted).Sum(r => r.Count)));
    }

    public async Task AddAsync(Event item)
    {
        _context.Events.Add(item);
        await _context.SaveChangesAsync();
    }

    public Task SaveAsync()
    {
        return _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Event item)
    {
        _context.Events.Remove(item);
        await _context.SaveChangesAsync();
    }

    public Task<int> CountPendingReviewAsync()
    {
        return _context.Events.CountAsync(e => !e.IsPublished && e.ReviewStatus == ContentReviewStatus.PendingReview);
    }

    public Task<List<EventRegistration>> GetRegistrationsAsync(int id)
    {
        return _context.EventRegistrations
            .AsNoTracking()
            .Where(r => r.EventId == id)
            .OrderBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .ToListAsync();
    }

    public Task<EventRegistration?> GetRegistrationAsync(int id, int registrationId)
    {
        return _context.EventRegistrations.FirstOrDefaultAsync(r => r.EventId == id && r.Id == registrationId);
    }

    public async Task AddRegistrationDirectAsync(EventRegistration registration)
    {
        _context.EventRegistrations.Add(registration);
        await _context.SaveChangesAsync();
    }

    public async Task<List<EventRegistration>> PromoteWaitlistAsync(int id, int? capacity)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var confirmed = await _context.EventRegistrations.CountAsync(r =>
            r.EventId == id && r.Status == RegistrationStatus.Confirmed);

        var free = capacity is null ? int.MaxValue : capacity.Value - confirmed;

        if (free <= 0)
        {
            await transaction.CommitAsync();
            return new List<EventRegistration>();
        }

        var waiting = await _context.EventRegistrations
            .Where(r => r.EventId == id && r.Status == RegistrationStatus.Waitlisted)
            .OrderBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Take(free)
            .ToListAsync();

        foreach (var registration in waiting)
        {
            registration.Status = RegistrationStatus.Confirmed;
            registration.StatusChangedAt = DateTime.Now;
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return waiting;
    }

    public Task<List<Event>> GetWithOpenMinimumRuleAsync()
    {
        return _context.Events
            .AsNoTracking()
            .Where(e => e.IsPublished
                && e.Participation != ParticipationType.None
                && e.MinParticipants != null
                && e.CancelledAt == null
                && e.GoAheadAt == null)
            .ToListAsync();
    }
}
