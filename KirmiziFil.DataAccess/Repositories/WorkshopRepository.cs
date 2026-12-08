using System.Data;
using KirmiziFil.DataAccess;
using KirmiziFil.Entities;
using Microsoft.EntityFrameworkCore;

namespace KirmiziFil.DataAccess.Repositories;

public class WorkshopRepository : IWorkshopRepository
{
    private readonly AppDbContext _context;

    public WorkshopRepository(AppDbContext context)
    {
        _context = context;
    }

    private IQueryable<Workshop> OpenWorkshops(DateTime from, WorkshopKind kind)
    {
        return _context.Workshops
            .Where(w => w.IsPublished
                && w.Kind == kind
                && w.Sessions.Any()
                && w.Sessions.Min(s => s.StartDate) >= from);
    }

    public async Task<IReadOnlyList<Workshop>> GetOpenAsync(DateTime from, WorkshopKind kind = WorkshopKind.Workshop)
    {
        return await OpenWorkshops(from, kind)
            .AsNoTracking()
            .Include(w => w.Sessions.OrderBy(s => s.StartDate))
            .OrderBy(w => w.Sessions.Min(s => s.StartDate))
            .ToListAsync();
    }

    public Task<Workshop?> GetBySlugAsync(string slug, WorkshopKind kind = WorkshopKind.Workshop)
    {
        return _context.Workshops
            .AsNoTracking()
            .Include(w => w.Sessions.OrderBy(s => s.StartDate))
            .FirstOrDefaultAsync(w => w.IsPublished && w.Kind == kind && w.Slug == slug);
    }

    public async Task<Dictionary<int, int>> GetConfirmedCountsAsync(IEnumerable<int> workshopIds)
    {
        var ids = workshopIds.ToList();

        return await _context.WorkshopRegistrations
            .Where(r => ids.Contains(r.WorkshopId) && r.Status == RegistrationStatus.Confirmed)
            .GroupBy(r => r.WorkshopId)
            .Select(g => new { WorkshopId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.WorkshopId, x => x.Count);
    }

    public Task<bool> HasActiveRegistrationAsync(int workshopId, string email)
    {
        return _context.WorkshopRegistrations.AnyAsync(r =>
            r.WorkshopId == workshopId &&
            r.Email == email &&
            r.Status != RegistrationStatus.Cancelled);
    }

    public async Task<RegistrationStatus> AddRegistrationAsync(WorkshopRegistration registration, int? capacity)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var confirmedCount = await _context.WorkshopRegistrations.CountAsync(r =>
            r.WorkshopId == registration.WorkshopId &&
            r.Status == RegistrationStatus.Confirmed);

        // Kontenjan yoksa (sınırsız) herkes onaylı.
        registration.Status = capacity is null || confirmedCount < capacity
            ? RegistrationStatus.Confirmed
            : RegistrationStatus.Waitlisted;

        _context.WorkshopRegistrations.Add(registration);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return registration.Status;
    }

    public Task<List<Workshop>> GetAllForAdminAsync(WorkshopKind? kind = null)
    {
        return _context.Workshops
            .AsNoTracking()
            .Where(w => kind == null || w.Kind == kind)
            .Include(w => w.Sessions.OrderBy(s => s.StartDate))
            .OrderByDescending(w => w.Sessions.Max(s => (DateTime?)s.StartDate) ?? w.CreatedAt)
            .ToListAsync();
    }

    public Task<Workshop?> GetByIdAsync(int id)
    {
        return _context.Workshops
            .Include(w => w.Sessions)
            .FirstOrDefaultAsync(w => w.Id == id);
    }

    public Task<bool> SlugExistsAsync(string slug, int? excludeId)
    {
        return _context.Workshops.AnyAsync(w => w.Slug == slug && (excludeId == null || w.Id != excludeId));
    }

    public async Task<Dictionary<int, RegistrationCounts>> GetRegistrationCountsAsync(IEnumerable<int> workshopIds)
    {
        var ids = workshopIds.ToList();

        var rows = await _context.WorkshopRegistrations
            .Where(r => ids.Contains(r.WorkshopId) && r.Status != RegistrationStatus.Cancelled)
            .GroupBy(r => new { r.WorkshopId, r.Status })
            .Select(g => new { g.Key.WorkshopId, g.Key.Status, Count = g.Count() })
            .ToListAsync();

        return rows
            .GroupBy(r => r.WorkshopId)
            .ToDictionary(
                g => g.Key,
                g => new RegistrationCounts(
                    g.Where(r => r.Status == RegistrationStatus.Confirmed).Sum(r => r.Count),
                    g.Where(r => r.Status == RegistrationStatus.Waitlisted).Sum(r => r.Count)));
    }

    public async Task AddAsync(Workshop workshop)
    {
        _context.Workshops.Add(workshop);
        await _context.SaveChangesAsync();
    }

    public Task SaveAsync()
    {
        return _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Workshop workshop)
    {
        _context.Workshops.Remove(workshop);
        await _context.SaveChangesAsync();
    }

    public Task<int> CountPendingReviewAsync(WorkshopKind? kind = null)
    {
        return _context.Workshops.CountAsync(w =>
            !w.IsPublished && w.ReviewStatus == ContentReviewStatus.PendingReview && (kind == null || w.Kind == kind));
    }

    public Task<List<WorkshopRegistration>> GetRegistrationsAsync(int id)
    {
        return _context.WorkshopRegistrations
            .AsNoTracking()
            .Where(r => r.WorkshopId == id)
            .OrderBy(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .ToListAsync();
    }

    public Task<WorkshopRegistration?> GetRegistrationAsync(int id, int registrationId)
    {
        return _context.WorkshopRegistrations.FirstOrDefaultAsync(r => r.WorkshopId == id && r.Id == registrationId);
    }

    public async Task AddRegistrationDirectAsync(WorkshopRegistration registration)
    {
        _context.WorkshopRegistrations.Add(registration);
        await _context.SaveChangesAsync();
    }

    public async Task<List<WorkshopRegistration>> PromoteWaitlistAsync(int id, int? capacity)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var confirmed = await _context.WorkshopRegistrations.CountAsync(r =>
            r.WorkshopId == id && r.Status == RegistrationStatus.Confirmed);

        var free = capacity is null ? int.MaxValue : capacity.Value - confirmed;

        if (free <= 0)
        {
            await transaction.CommitAsync();
            return new List<WorkshopRegistration>();
        }

        var waiting = await _context.WorkshopRegistrations
            .Where(r => r.WorkshopId == id && r.Status == RegistrationStatus.Waitlisted)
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

    public Task<List<Workshop>> GetWithOpenMinimumRuleAsync()
    {
        return _context.Workshops
            .AsNoTracking()
            .Include(w => w.Sessions)
            .Where(w => w.IsPublished
                && w.MinParticipants != null
                && w.CancelledAt == null
                && w.GoAheadAt == null)
            .ToListAsync();
    }

    public Task<List<SessionAttendance>> GetSessionAttendanceAsync(int workshopId)
    {
        var sessionIds = _context.WorkshopSessions.Where(s => s.WorkshopId == workshopId).Select(s => s.Id);

        return _context.SessionAttendances
            .AsNoTracking()
            .Where(a => sessionIds.Contains(a.SessionId))
            .ToListAsync();
    }

    public async Task SetSessionAttendanceAsync(int sessionId, int registrationId, bool? attended)
    {
        var existing = await _context.SessionAttendances
            .FirstOrDefaultAsync(a => a.SessionId == sessionId && a.RegistrationId == registrationId);

        if (attended is null)
        {
            if (existing is not null)
            {
                _context.SessionAttendances.Remove(existing);
                await _context.SaveChangesAsync();
            }

            return;
        }

        if (existing is null)
        {
            _context.SessionAttendances.Add(new SessionAttendance
            {
                SessionId = sessionId,
                RegistrationId = registrationId,
                Attended = attended.Value,
                MarkedAt = DateTime.Now
            });
        }
        else
        {
            existing.Attended = attended.Value;
            existing.MarkedAt = DateTime.Now;
        }

        await _context.SaveChangesAsync();
    }
}
