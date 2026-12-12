using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class MeetingRepository : IMeetingRepository
{
    private readonly AppDbContext _context;

    public MeetingRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<(List<Meeting> Items, int Total)> GetPageAsync(MeetingKind? kind, int? year, string? search, int skip, int take)
    {
        var query = _context.Meetings.AsNoTracking().AsQueryable();

        if (kind is MeetingKind k)
        {
            query = query.Where(m => m.Kind == k);
        }

        if (year is int y)
        {
            var from = new DateTime(y, 1, 1);
            var to = from.AddYears(1);
            query = query.Where(m => m.StartsAt >= from && m.StartsAt < to);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(m => m.Title.Contains(s) || (m.Organization != null && m.Organization.Contains(s))
                                     || (m.Notes != null && m.Notes.Contains(s))
                                     || m.Decisions.Any(d => d.Text.Contains(s))
                                     || m.Participants.Any(p => p.Name.Contains(s)));
        }

        var total = await query.CountAsync();
        var items = await query
            .Include(m => m.Participants)
            .Include(m => m.Decisions)
            .OrderByDescending(m => m.StartsAt).ThenByDescending(m => m.Id)
            .Skip(skip).Take(take)
            .AsSplitQuery()
            .ToListAsync();

        return (items, total);
    }

    public Task<List<int>> GetYearsAsync()
    {
        return _context.Meetings.AsNoTracking()
            .Select(m => m.StartsAt.Year)
            .Distinct()
            .OrderByDescending(y => y)
            .ToListAsync();
    }

    public Task<Meeting?> GetAsync(int id)
    {
        return _context.Meetings
            .Include(m => m.Participants.OrderBy(p => p.SortOrder).ThenBy(p => p.Id))
            .Include(m => m.Decisions.OrderBy(d => d.SortOrder).ThenBy(d => d.Id))
            .Include(m => m.Workshop)
            .Include(m => m.Event)
            .AsSplitQuery()
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    public Task<List<Meeting>> GetBetweenAsync(DateTime from, DateTime to)
    {
        return _context.Meetings.AsNoTracking()
            .Where(m => m.StartsAt >= from && m.StartsAt < to)
            .OrderBy(m => m.StartsAt)
            .ToListAsync();
    }

    private IQueryable<MeetingDecision> Unclear(IQueryable<MeetingDecision> query, DateTime unclearBefore)
    {
        var today = DateTime.Today;

        return query.Where(d =>
            (d.Status == DecisionStatus.Pending || d.Status == DecisionStatus.InProgress)
            && ((d.DueDate != null && d.DueDate < today)
                || (d.DueDate == null && d.Status == DecisionStatus.Pending && d.Meeting!.StartsAt < unclearBefore)));
    }

    public async Task<(List<MeetingDecision> Items, int Total)> GetDecisionsAsync(DecisionFilter filter, int? year, DateTime unclearBefore, int skip, int take)
    {
        var query = _context.MeetingDecisions.AsNoTracking().Include(d => d.Meeting).AsQueryable();

        if (year is int y)
        {
            var from = new DateTime(y, 1, 1);
            var to = from.AddYears(1);
            query = query.Where(d => d.Meeting!.StartsAt >= from && d.Meeting.StartsAt < to);
        }

        query = filter switch
        {
            DecisionFilter.Unclear => Unclear(query, unclearBefore),
            DecisionFilter.Open => query.Where(d => d.Status == DecisionStatus.Pending || d.Status == DecisionStatus.InProgress),
            DecisionFilter.Done => query.Where(d => d.Status == DecisionStatus.Done),
            DecisionFilter.NotDone => query.Where(d => d.Status == DecisionStatus.NotDone),
            _ => query
        };

        var total = await query.CountAsync();

        var ordered = filter is DecisionFilter.Done or DecisionFilter.NotDone
            ? query.OrderByDescending(d => d.StatusChangedAt).ThenByDescending(d => d.Id)
            : query.OrderBy(d => d.DueDate == null).ThenBy(d => d.DueDate).ThenBy(d => d.Meeting!.StartsAt).ThenBy(d => d.SortOrder);

        return (await ordered.Skip(skip).Take(take).ToListAsync(), total);
    }

    public Task<int> CountUnclearAsync(DateTime unclearBefore)
    {
        return Unclear(_context.MeetingDecisions.AsQueryable(), unclearBefore).CountAsync();
    }

    public Task<List<MeetingDecision>> GetDueForReminderAsync(DateTime unclearBefore, DateTime remindedBefore)
    {
        return Unclear(_context.MeetingDecisions.Include(d => d.Meeting), unclearBefore)
            .Where(d => d.LastReminderAt == null || d.LastReminderAt < remindedBefore)
            .OrderBy(d => d.DueDate)
            .ToListAsync();
    }

    public Task<MeetingDecision?> GetDecisionAsync(int id)
    {
        return _context.MeetingDecisions.FirstOrDefaultAsync(d => d.Id == id);
    }

    public Task<List<MeetingTemplate>> GetTemplatesAsync()
    {
        return _context.MeetingTemplates.AsNoTracking().OrderBy(t => t.SortOrder).ThenBy(t => t.Name).ToListAsync();
    }

    public Task<MeetingTemplate?> GetTemplateAsync(int id)
    {
        return _context.MeetingTemplates.FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<List<MeetingActivityOption>> GetActivityOptionsAsync(DateTime from, DateTime to)
    {
        var workshops = await _context.Workshops.AsNoTracking()
            .Select(w => new { w.Id, w.Title, w.Kind, Start = w.Sessions.Min(s => (DateTime?)s.StartDate) })
            .Where(w => w.Start != null && w.Start >= from && w.Start < to)
            .ToListAsync();

        var events = await _context.Events.AsNoTracking()
            .Where(e => e.StartDate >= from && e.StartDate < to)
            .Select(e => new { e.Id, e.Title, e.StartDate })
            .ToListAsync();

        return workshops.Select(w => new MeetingActivityOption(false, w.Id, w.Title, w.Start!.Value, w.Kind == WorkshopKind.Course))
            .Concat(events.Select(e => new MeetingActivityOption(true, e.Id, e.Title, e.StartDate, false)))
            .OrderByDescending(o => o.Start)
            .ToList();
    }

    public async Task<(int Registered, int? Attended, string Title, DateTime? Start, string? Location)?> GetActivityCountsAsync(bool isEvent, int id)
    {
        if (isEvent)
        {
            var e = await _context.Events.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);

            if (e is null)
            {
                return null;
            }

            var regs = await _context.EventRegistrations.AsNoTracking()
                .Where(r => r.EventId == id && r.Status == RegistrationStatus.Confirmed)
                .Select(r => r.Attended).ToListAsync();

            return (regs.Count, regs.Any(a => a is not null) ? regs.Count(a => a == true) : null, e.Title, e.StartDate, e.Location);
        }

        var w = await _context.Workshops.AsNoTracking().Include(x => x.Sessions).FirstOrDefaultAsync(x => x.Id == id);

        if (w is null)
        {
            return null;
        }

        var registrations = await _context.WorkshopRegistrations.AsNoTracking()
            .Where(r => r.WorkshopId == id && r.Status == RegistrationStatus.Confirmed)
            .Select(r => new { r.Id, r.Attended }).ToListAsync();

        int? attended;

        if (w.Kind == WorkshopKind.Course)
        {
            // Kurslarda ders ders yoklama: en az bir derse gelen kişi sayısı
            var sessionIds = w.Sessions.Select(s => s.Id).ToList();
            var marked = await _context.SessionAttendances.AsNoTracking()
                .Where(a => sessionIds.Contains(a.SessionId))
                .Select(a => new { a.RegistrationId, a.Attended }).ToListAsync();

            attended = marked.Count == 0 ? null : marked.Where(a => a.Attended).Select(a => a.RegistrationId).Distinct().Count();
        }
        else
        {
            attended = registrations.Any(r => r.Attended is not null) ? registrations.Count(r => r.Attended == true) : null;
        }

        var first = w.Sessions.OrderBy(s => s.StartDate).FirstOrDefault();
        return (registrations.Count, attended, w.Title, first?.StartDate, w.Location);
    }

    public void Add(Meeting meeting) => _context.Meetings.Add(meeting);

    public void Add(MeetingTemplate template) => _context.MeetingTemplates.Add(template);

    public void Remove(Meeting meeting) => _context.Meetings.Remove(meeting);

    public void Remove(MeetingTemplate template) => _context.MeetingTemplates.Remove(template);

    public void RemoveRange(IEnumerable<MeetingParticipant> participants) => _context.MeetingParticipants.RemoveRange(participants);

    public void RemoveRange(IEnumerable<MeetingDecision> decisions) => _context.MeetingDecisions.RemoveRange(decisions);

    public Task SaveAsync() => _context.SaveChangesAsync();
}
