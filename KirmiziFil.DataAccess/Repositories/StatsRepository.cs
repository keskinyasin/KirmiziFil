using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class StatsRepository : IStatsRepository
{
    private readonly AppDbContext _context;

    public StatsRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<List<RegistrationRow>> GetRegistrationsCreatedAsync(DateTime from, DateTime to)
    {
        var workshops = await _context.WorkshopRegistrations.AsNoTracking()
            .Where(r => r.CreatedAt >= from && r.CreatedAt < to)
            .Select(r => new RegistrationRow(false, r.Workshop!.Kind == WorkshopKind.Course, r.WorkshopId, r.Status, r.CreatedAt, r.StatusChangedAt, r.CancelledBy, r.Attended))
            .ToListAsync();

        var events = await _context.EventRegistrations.AsNoTracking()
            .Where(r => r.CreatedAt >= from && r.CreatedAt < to)
            .Select(r => new RegistrationRow(true, false, r.EventId, r.Status, r.CreatedAt, r.StatusChangedAt, r.CancelledBy, r.Attended))
            .ToListAsync();

        return workshops.Concat(events).ToList();
    }

    public async Task<List<RegistrationRow>> GetRegistrationsCancelledAsync(DateTime from, DateTime to)
    {
        var workshops = await _context.WorkshopRegistrations.AsNoTracking()
            .Where(r => r.Status == RegistrationStatus.Cancelled && r.StatusChangedAt >= from && r.StatusChangedAt < to)
            .Select(r => new RegistrationRow(false, r.Workshop!.Kind == WorkshopKind.Course, r.WorkshopId, r.Status, r.CreatedAt, r.StatusChangedAt, r.CancelledBy, r.Attended))
            .ToListAsync();

        var events = await _context.EventRegistrations.AsNoTracking()
            .Where(r => r.Status == RegistrationStatus.Cancelled && r.StatusChangedAt >= from && r.StatusChangedAt < to)
            .Select(r => new RegistrationRow(true, false, r.EventId, r.Status, r.CreatedAt, r.StatusChangedAt, r.CancelledBy, r.Attended))
            .ToListAsync();

        return workshops.Concat(events).ToList();
    }

    public async Task<List<ActivityRow>> GetActivitiesAsync(DateTime from, DateTime to)
    {
        var workshops = await _context.Workshops.AsNoTracking()
            .Where(w => w.IsPublished || w.CancelledAt != null)
            .Where(w => w.Sessions.Any())
            .Select(w => new
            {
                w.Id,
                w.Title,
                IsCourse = w.Kind == WorkshopKind.Course,
                Start = w.Sessions.Min(s => s.StartDate),
                End = w.Sessions.Max(s => s.EndDate),
                SessionCount = w.Sessions.Count,
                w.Capacity,
                w.MinParticipants,
                w.IsPublished,
                w.CancelledAt,
                w.CertificateEnabled,
                Confirmed = w.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed),
                Waitlisted = w.Registrations.Count(r => r.Status == RegistrationStatus.Waitlisted),
                Cancelled = w.Registrations.Count(r => r.Status == RegistrationStatus.Cancelled),
                Yes = w.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed && r.Attended == true),
                No = w.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed && r.Attended == false)
            })
            .Where(w => w.Start >= from && w.Start < to)
            .ToListAsync();

        var events = await _context.Events.AsNoTracking()
            .Where(e => e.IsPublished || e.CancelledAt != null)
            .Where(e => e.StartDate >= from && e.StartDate < to)
            .Select(e => new
            {
                e.Id,
                e.Title,
                e.StartDate,
                e.EndDate,
                e.Capacity,
                e.MinParticipants,
                e.IsPublished,
                e.CancelledAt,
                e.Participation,
                Confirmed = e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed),
                Waitlisted = e.Registrations.Count(r => r.Status == RegistrationStatus.Waitlisted),
                Cancelled = e.Registrations.Count(r => r.Status == RegistrationStatus.Cancelled),
                Yes = e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed && r.Attended == true),
                No = e.Registrations.Count(r => r.Status == RegistrationStatus.Confirmed && r.Attended == false)
            })
            .ToListAsync();

        return workshops
            .Select(w => new ActivityRow(false, w.IsCourse, w.Id, w.Title, w.Start, w.End, w.SessionCount, w.Capacity, w.MinParticipants,
                w.IsPublished, w.CancelledAt, true, w.CertificateEnabled, w.Confirmed, w.Waitlisted, w.Cancelled, w.Yes, w.No))
            .Concat(events.Select(e => new ActivityRow(true, false, e.Id, e.Title, e.StartDate, e.EndDate ?? e.StartDate, 1,
                e.Participation == ParticipationType.Registration ? e.Capacity : null, e.MinParticipants,
                e.IsPublished, e.CancelledAt, e.Participation != ParticipationType.None, false, e.Confirmed, e.Waitlisted, e.Cancelled, e.Yes, e.No)))
            .ToList();
    }

    public async Task<(int Present, int Absent)> GetCourseAttendanceAsync(DateTime from, DateTime to)
    {
        var rows = await _context.SessionAttendances.AsNoTracking()
            .Join(_context.WorkshopSessions, a => a.SessionId, s => s.Id, (a, s) => new { a.Attended, s.StartDate })
            .Where(x => x.StartDate >= from && x.StartDate < to)
            .GroupBy(x => x.Attended)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToListAsync();

        return (rows.FirstOrDefault(r => r.Key)?.Count ?? 0, rows.FirstOrDefault(r => !r.Key)?.Count ?? 0);
    }

    public async Task<List<(SuggestionTopic Topic, SuggestionStatus Status)>> GetSuggestionsAsync(DateTime from, DateTime to)
    {
        var rows = await _context.Suggestions.AsNoTracking()
            .Where(s => s.CreatedAt >= from && s.CreatedAt < to)
            .Select(s => new { s.Topic, s.Status })
            .ToListAsync();

        return rows.Select(r => (r.Topic, r.Status)).ToList();
    }

    public Task<int> CountUnreadSuggestionsAsync()
    {
        return _context.Suggestions.CountAsync(s => s.Status == SuggestionStatus.New);
    }

    public async Task<List<(string Category, RepairRequestStatus Status)>> GetRepairRequestsAsync(DateTime from, DateTime to)
    {
        var rows = await _context.RepairRequests.AsNoTracking()
            .Where(r => r.CreatedAt >= from && r.CreatedAt < to)
            .Select(r => new { r.ItemCategory, r.Status })
            .ToListAsync();

        return rows.Select(r => (r.ItemCategory, r.Status)).ToList();
    }

    public async Task<(int Total, int New)> GetNewsletterAsync(DateTime from, DateTime to)
    {
        var total = await _context.NewsletterSubscribers.CountAsync(s => s.CreatedAt < to);
        var added = await _context.NewsletterSubscribers.CountAsync(s => s.CreatedAt >= from && s.CreatedAt < to);
        return (total, added);
    }

    public async Task<Dictionary<string, int>> GetReminderChannelsAsync(DateTime from, DateTime to)
    {
        return await _context.ReminderLogs.AsNoTracking()
            .Where(r => r.CreatedAt >= from && r.CreatedAt < to)
            .GroupBy(r => r.Channel)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);
    }
}
